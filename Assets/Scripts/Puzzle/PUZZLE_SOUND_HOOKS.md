# Ήχοι στα δωμάτια με τα παζλ

Οδηγίες για όποιον βάζει ήχους στα παζλ. Δεν χρειάζεται να αλλάξετε κάτι στον κώδικα του παζλ. Γράφετε ένα δικό σας μικρό script που «ακούει» τα γεγονότα και παίζει τον ήχο που θέλετε.

## Πού είναι ο κώδικας

| Τι | Πού |
|---|---|
| Τα γεγονότα (events) | `Assets/Scripts/Puzzle/ChapterPuzzleBridge.cs`, στην αρχή της κλάσης, κάτω από το σχόλιο «What happens in the puzzle» |
| Οι ήχοι που παίζουν ήδη | Στο ίδιο αρχείο, στη μέθοδο `HandlePuzzleEvent` στο τέλος |
| Το component στη σκηνή | Σε κάθε σκηνή `Chapter_00` έως `Chapter_06`, πάνω στο αντικείμενο `Puzzle` |

## Τα γεγονότα

Κάθε γεγονός είναι ένα C# `event`. Όσα έχουν όρισμα δίνουν το id της γραμμής ή του αντικειμένου, ώστε να παίξετε άλλο ήχο ανά αντικείμενο αν θέλετε.

### Γκαλερί (δωμάτιο 5)

| Γεγονός | Πότε | Όρισμα |
|---|---|---|
| `PaintingPickedUp` | Η Felicity σηκώνει έναν πίνακα από το πάτωμα ή τον κατεβάζει από καβαλέτο | id πίνακα, π.χ. `p1` |
| `PaintingPutDown` | Αφήνει τον πίνακα που κρατά, σε καβαλέτο ή στο πάτωμα, σωστά ή λάθος | id πίνακα |
| `ObjectPlaced` | Ο πίνακας μπήκε στο δικό του καβαλέτο. Έρχεται αμέσως μετά το `PaintingPutDown` | id πίνακα |

### Διακόπτες και γραμμές (όλα τα δωμάτια)

| Γεγονός | Πότε | Όρισμα |
|---|---|---|
| `SwitchShifted` | Πάτησε διακόπτη και η γραμμή κουνήθηκε σωστά | id γραμμής, π.χ. `R3` |
| `SwitchBlocked` | Πάτησε διακόπτη αλλά η γραμμή δεν μπορεί να κουνηθεί, γιατί κάτι είναι στην άκρη της ή η ίδια στέκεται εκεί | χωρίς όρισμα |
| `LineSkipped` | Μια γραμμή που κουνιέται μόνη της (ο συνάδελφος στο γραφείο, δωμάτιο 2) δεν μπορεί άλλο να κουνηθεί αυτόν τον γύρο. Το παιχνίδι συνεχίζει χωρίς αυτήν | id γραμμής |

### Φως από το παράθυρο (δωμάτια 4 και 6)

| Γεγονός | Πότε | Όρισμα |
|---|---|---|
| `ObjectUncovered` | Ένα σκεπασμένο αντικείμενο μπήκε στο φως και έφυγε το σεντόνι του | id αντικειμένου |

### Σωστή θέση και γάτα

| Γεγονός | Πότε | Όρισμα |
|---|---|---|
| `ObjectPlaced` | Ένα αντικείμενο μπήκε στη θέση που ζητά το δωμάτιο (στο ατελιέ, δωμάτιο 4, στο σημάδι του, στη γκαλερί στο καβαλέτο του) | id αντικειμένου |
| `FollowerJoined` | Η γάτα αρχίζει να ακολουθεί τη Felicity (δωμάτιο 6) | id, εδώ `basket` |
| `FollowerHome` | Η γάτα μπήκε στο καλάθι της. Στο δωμάτιο 3 το ίδιο γεγονός έρχεται όταν τα πιάτα ή τα άπλυτα φτάσουν στη θέση τους | id αντικειμένου |

### Υπόλοιπα που υπήρχαν ήδη

`MemoryFound`, `MemoryLost`, `PuzzleRestarted`, `PuzzleSolved`, `ExitOpened`. Η περιγραφή τους είναι πάνω από κάθε γεγονός μέσα στο αρχείο.

## Ήχοι που παίζουν ήδη

Για να μην ακουστεί κάτι διπλό, αυτοί παίζουν ήδη μέσα από το `ChapterPuzzleBridge.cs`.

| Πότε | Ήχος |
|---|---|
| Κάθε γραμμή που κουνιέται | `AudioManager.Instance.PlayLineMoving()` |
| Μάζεμα ανάμνησης ή αντικειμένου | `SFXID.CollectMemory` |
| Άνοιγμα της πόρτας εξόδου | `SFXID.OpenDoor` |
| Τα βήματα της Felicity στο πλέγμα | `PlayerAudio.WalkingSound()` |
| Νιαούρισμα της γάτας όταν την παίρνει και όταν μπαίνει στο καλάθι | Δικό του `AudioSource`, με τα clips στα πεδία `Follower Join Sound` και `Follower Home Sound` του component στη σκηνή `Chapter_06` |

Αν θέλετε να περάσουν τα νιαουρίσματα από το `AudioManager`, αδειάστε αυτά τα δύο πεδία στη σκηνή και παίξτε τον ήχο από τα `FollowerJoined` και `FollowerHome`. Αν θέλετε να αλλάξει κάποιος από τους υπόλοιπους, πείτε το στον Χάρη.

## Παράδειγμα

Ένα script που μπαίνει στο ίδιο αντικείμενο `Puzzle` με το `ChapterPuzzleBridge`. Τα ονόματα των `SFXID` είναι παραδείγματα, βάλτε αυτά που έχετε εσείς.

```csharp
using UnityEngine;

public class PuzzleSounds : MonoBehaviour
{
    [SerializeField] private ChapterPuzzleBridge bridge;

    private void OnEnable()
    {
        if (bridge == null) bridge = GetComponent<ChapterPuzzleBridge>();
        if (bridge == null) return;
        bridge.SwitchShifted += OnSwitchShifted;
        bridge.SwitchBlocked += OnSwitchBlocked;
        bridge.PaintingPickedUp += OnPaintingPickedUp;
        bridge.PaintingPutDown += OnPaintingPutDown;
        bridge.FollowerHome += OnFollowerHome;
    }

    private void OnDisable()
    {
        if (bridge == null) return;
        bridge.SwitchShifted -= OnSwitchShifted;
        bridge.SwitchBlocked -= OnSwitchBlocked;
        bridge.PaintingPickedUp -= OnPaintingPickedUp;
        bridge.PaintingPutDown -= OnPaintingPutDown;
        bridge.FollowerHome -= OnFollowerHome;
    }

    private void OnSwitchShifted(string line) => Play(SFXID.SwitchOk);
    private void OnSwitchBlocked() => Play(SFXID.SwitchBlocked);
    private void OnPaintingPickedUp(string painting) => Play(SFXID.PaintingUp);
    private void OnPaintingPutDown(string painting) => Play(SFXID.PaintingDown);
    private void OnFollowerHome(string id)
    {
        if (id == "basket") Play(SFXID.CatInBasket);
    }

    private static void Play(SFXID id)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(id);
    }
}
```

Πάντα να γράφετε `-=` στο `OnDisable`, για να μη μείνει συνδεδεμένο όταν φορτώνει άλλο chapter.

## Πώς βλέπετε ότι δουλεύει

Στο Component του `ChapterPuzzleBridge` υπάρχει η επιλογή `Log Events`. Όταν είναι ανοιχτή, κάθε γεγονός γράφεται στο Console με την ετικέτα `[PuzzleBridge]`, π.χ. `[PuzzleBridge] PaintingPickedUp p1`. Γράψτε `PuzzleBridge` στο φίλτρο του Console και παίξτε το δωμάτιο. Στο build δεν γράφεται τίποτα.
