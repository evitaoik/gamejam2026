using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using ShiftHappens.Puzzles;

/*
 * The first room teaches the controls with the artist's hint cards
 * (Assets/Art/UI/bubbles_spritesheet.png). The sheet holds four cards, one per
 * row, each drawn in seven frames that pop it in. Every card floats over the
 * thing it is about, shows once, and goes away as soon as the player has done
 * what it says:
 *
 *   WASD to move           over her when the room starts, until she takes a step
 *   E / SPACE to interact  over the first switch she stands on, until she presses
 *   COLLECT MEMORIES       over the memory, after that first press, until she has it
 *   SHIFT to sprint        over her in the hallway after the room, until she runs
 *
 * ChapterPuzzleBridge adds this component by itself when its Hint Cards field
 * holds the sheet, so only the Chapter that sets it (Chapter_00) shows cards.
 *
 * The cards are drawn on a screen overlay at the spot over their target, not
 * in the room itself: in the doorway of the exit a card in the room was
 * hidden behind the wall.
 */
public class PuzzleHintCards : MonoBehaviour
{
    private enum Card { Move = 0, Interact = 1, Memories = 2, Sprint = 3 }

    // Layout of the sheet: 12 columns by 5 rows of equal frames (258 x 84
    // pixels). The cards are the first 4 rows; of each row the first 7
    // frames are used.
    private const int SheetColumns = 12, SheetRows = 5, Frames = 7;
    private const float FramesPerSecond = 18f;
    private const float CardScreenHeight = 0.11f; // a card's height, as a part of the screen's
    private const float HeightCells = 2.1f;      // how far above its target, in cells
    private const float SprintCardSeconds = 8f;  // the hallway card goes by itself after this

    private ChapterPuzzleBridge bridge;
    private Sprite[,] frames;
    private float cell = 1f;                     // one grid cell in world units
    private Cell interactAt;                     // the switch the interact card stands over

    private Canvas overlay;

    private sealed class Shown
    {
        public Image renderer;
        public Card card;
        public bool leaving;
        public float since;
    }

    private readonly Dictionary<Card, Shown> shown = new Dictionary<Card, Shown>();
    private readonly HashSet<Card> used = new HashSet<Card>();

    public void Setup(ChapterPuzzleBridge owner, Texture2D sheet)
    {
        bridge = owner;
        int w = sheet.width / SheetColumns, h = sheet.height / SheetRows;
        frames = new Sprite[SheetRows, Frames];
        for (int row = 0; row < SheetRows; row++)
            for (int f = 0; f < Frames; f++)
            {
                // Texture rows count from the bottom, the sheet's from the top.
                var rect = new Rect(f * w, sheet.height - (row + 1) * h, w, h);
                frames[row, f] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), 100f);
                frames[row, f].name = $"Hint card {row} frame {f}";
            }

        bridge.GridTookHer += () => Show(Card.Move);
        bridge.SwitchShifted += _ => AfterPress();
        bridge.SwitchBlocked += AfterPress;
        bridge.MemoryFound += _ => Hide(Card.Memories);
        bridge.HandedBackToHallway += () =>
        {
            Hide(Card.Move);
            Hide(Card.Interact);
            Hide(Card.Memories);
            Show(Card.Sprint);
        };
        if (bridge.View != null) bridge.View.StepShown += HandleStep;
    }

    private void OnDestroy()
    {
        if (bridge != null && bridge.View != null) bridge.View.StepShown -= HandleStep;
    }

    // A step she walked ends the move card; standing on a switch for the
    // first time brings up the interact card over it.
    private void HandleStep(PuzzleState before, PuzzleState after)
    {
        if (before.player != after.player) Hide(Card.Move);
        if (used.Contains(Card.Interact) || bridge.Puzzle == null || bridge.Puzzle.Level == null) return;
        foreach (var sw in bridge.Puzzle.Level.switches)
            if (sw.cell == after.player) { interactAt = sw.cell; Show(Card.Interact); return; }
    }

    // Her first press, whatever it did, means she has the idea. The memory
    // card follows, if the room has a memory she has not taken yet.
    private void AfterPress()
    {
        if (!shown.ContainsKey(Card.Interact)) return;
        Hide(Card.Interact);
        if (MemoryIndex() >= 0 && !bridge.Puzzle.Session.engine.MemoriesFound(bridge.Puzzle.Session.Current))
            Show(Card.Memories);
    }

    private int MemoryIndex()
    {
        var level = bridge.Puzzle != null ? bridge.Puzzle.Level : null;
        if (level == null) return -1;
        return level.objects.FindIndex(o => o.memory);
    }

    private void Show(Card card)
    {
        if (used.Contains(card) || frames == null) return;
        used.Add(card);
        if (overlay == null)
        {
            var canvasObject = new GameObject("Hint cards");
            canvasObject.transform.SetParent(transform, false);
            overlay = canvasObject.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 50;
        }
        var go = new GameObject($"Hint card {card}", typeof(RectTransform));
        go.transform.SetParent(overlay.transform, false);
        var renderer = go.AddComponent<Image>();
        renderer.sprite = frames[(int)card, 0];
        renderer.raycastTarget = false;
        renderer.enabled = false;           // placed on the first LateUpdate
        shown[card] = new Shown { renderer = renderer, card = card };
        Log($"show {card}");
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    private void Log(string what) => Debug.Log("[HintCards] " + what, this);

    private void Hide(Card card)
    {
        if (shown.TryGetValue(card, out var s) && !s.leaving)
        {
            s.leaving = true;
            s.since = 0f;
        }
    }

    private void LateUpdate()
    {
        if (shown.Count == 0) return;
        var cam = Camera.main;
        if (bridge != null && bridge.View != null)
            cell = Vector3.Distance(bridge.View.GridToWorld(0, 0), bridge.View.GridToWorld(0, 1));

        var finished = new List<Card>();
        foreach (var s in shown.Values)
        {
            if (s.renderer == null) { finished.Add(s.card); continue; }
            s.since += Time.deltaTime;

            if (s.card == Card.Sprint && !s.leaving && (SprintPressed() || s.since > SprintCardSeconds)) Hide(Card.Sprint);

            // Pop in over the seven frames and hold the last; leave by
            // playing them backwards, a little faster.
            int f = s.leaving
                ? Frames - 1 - Mathf.FloorToInt(s.since * FramesPerSecond * 1.5f)
                : Mathf.Min(Frames - 1, Mathf.FloorToInt(s.since * FramesPerSecond));
            if (f < 0) { Log($"hide {s.card}"); Destroy(s.renderer.gameObject); finished.Add(s.card); continue; }
            s.renderer.sprite = frames[(int)s.card, f];

            Vector3? at = Target(s.card);
            if (!at.HasValue) { Log($"{s.card} has nothing to stand over"); Destroy(s.renderer.gameObject); finished.Add(s.card); continue; }
            if (cam == null) continue;
            Vector3 screen = cam.WorldToScreenPoint(at.Value + Vector3.up * (HeightCells * cell));
            s.renderer.enabled = screen.z > 0f;   // behind the camera: not drawn
            var box = s.renderer.rectTransform;
            box.position = new Vector3(screen.x, screen.y, 0f);
            float high = Screen.height * CardScreenHeight;
            box.sizeDelta = new Vector2(high * s.renderer.sprite.rect.width / s.renderer.sprite.rect.height, high);
        }
        foreach (var c in finished) shown.Remove(c);
    }

    // Where a card stands: over her, over the switch she is on, or over the
    // memory wherever the lines have carried it.
    private Vector3? Target(Card card)
    {
        var player = bridge != null ? bridge.PlayerTransform : null;
        var session = bridge != null && bridge.Puzzle != null ? bridge.Puzzle.Session : null;
        switch (card)
        {
            case Card.Move:
            case Card.Sprint:
                return player != null ? player.position : (Vector3?)null;
            case Card.Interact:
                return bridge.View.GridToWorld(interactAt.r, interactAt.c);
            case Card.Memories:
                int m = MemoryIndex();
                if (session == null || m < 0) return null;
                Cell at = session.engine.Find(session.Current, m);
                if (at.r < 0) return null; // taken: the card goes with it
                return bridge.View.GridToWorld(at.r, at.c);
        }
        return null;
    }

    private static bool SprintPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
#else
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
    }
}
