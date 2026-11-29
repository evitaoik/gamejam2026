using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/*
 * After the first room, the artist's SHIFT card (Assets/Art/UI/bubbles_spritesheet.png)
 * tells the player she can sprint in the hallway. It floats over her, pops in
 * over seven frames, and goes away once she presses Shift or after a few seconds.
 *
 * The sheet also holds cards for moving, interacting and collecting memories.
 * They are not used: the room's own tutorial text already says all of that.
 *
 * ChapterPuzzleBridge adds this component by itself when its Hint Cards field
 * holds the sheet, so only the Chapter that sets it (Chapter_00) shows the card.
 *
 * The card is drawn on a screen overlay at the spot over her, not in the room
 * itself: in the doorway of the exit a card in the room was hidden behind the wall.
 */
public class PuzzleHintCards : MonoBehaviour
{
    // Layout of the sheet: 12 columns by 5 rows of equal frames (258 x 84
    // pixels). Row 3 is the SHIFT card; of it the first 7 frames are used.
    private const int SheetColumns = 12, SheetRows = 5, Frames = 7, SprintRow = 3;
    private const float FramesPerSecond = 18f;
    private const float CardScreenHeight = 0.11f; // the card's height, as a part of the screen's
    private const float HeightCells = 2.1f;      // how far above her, in cells
    private const float CardSeconds = 8f;        // the card goes by itself after this

    private ChapterPuzzleBridge bridge;
    private Sprite[] frames;
    private float cell = 1f;                     // one grid cell in world units

    private Image card;
    private bool shownOnce, leaving;
    private float since;

    public void Setup(ChapterPuzzleBridge owner, Texture2D sheet)
    {
        bridge = owner;
        int w = sheet.width / SheetColumns, h = sheet.height / SheetRows;
        frames = new Sprite[Frames];
        for (int f = 0; f < Frames; f++)
        {
            // Texture rows count from the bottom, the sheet's from the top.
            var rect = new Rect(f * w, sheet.height - (SprintRow + 1) * h, w, h);
            frames[f] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), 100f);
            frames[f].name = $"Sprint card frame {f}";
        }
        bridge.HandedBackToHallway += Show;
    }

    private void Show()
    {
        if (shownOnce || frames == null) return;
        shownOnce = true;
        var canvasObject = new GameObject("Hint cards");
        canvasObject.transform.SetParent(transform, false);
        var overlay = canvasObject.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 50;

        var go = new GameObject("Sprint card", typeof(RectTransform));
        go.transform.SetParent(overlay.transform, false);
        card = go.AddComponent<Image>();
        card.sprite = frames[0];
        card.raycastTarget = false;
        card.enabled = false;               // placed on the first LateUpdate
        since = 0f;
        Log("show Sprint");
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    private void Log(string what) => Debug.Log("[HintCards] " + what, this);

    private void LateUpdate()
    {
        if (card == null) return;
        since += Time.deltaTime;
        if (!leaving && (SprintPressed() || since > CardSeconds)) { leaving = true; since = 0f; }

        // Pop in over the seven frames and hold the last; leave by playing
        // them backwards, a little faster.
        int f = leaving
            ? Frames - 1 - Mathf.FloorToInt(since * FramesPerSecond * 1.5f)
            : Mathf.Min(Frames - 1, Mathf.FloorToInt(since * FramesPerSecond));
        var player = bridge != null ? bridge.PlayerTransform : null;
        if (f < 0 || player == null)
        {
            Log("hide Sprint");
            Destroy(card.transform.parent.gameObject);
            card = null;
            return;
        }
        card.sprite = frames[f];

        var cam = Camera.main;
        if (cam == null) return;
        if (bridge.View != null)
            cell = Vector3.Distance(bridge.View.GridToWorld(0, 0), bridge.View.GridToWorld(0, 1));
        Vector3 screen = cam.WorldToScreenPoint(player.position + Vector3.up * (HeightCells * cell));
        card.enabled = screen.z > 0f;       // behind the camera: not drawn
        var box = card.rectTransform;
        box.position = new Vector3(screen.x, screen.y, 0f);
        float high = Screen.height * CardScreenHeight;
        box.sizeDelta = new Vector2(high * card.sprite.rect.width / card.sprite.rect.height, high);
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
