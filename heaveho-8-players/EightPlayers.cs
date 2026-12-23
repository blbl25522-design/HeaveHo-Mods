using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Managers;

[BepInPlugin("heaveho.eightplayers", "Heave Ho 8 Players", "0.2.0")]
public class EightPlayersPlugin : BaseUnityPlugin
{
    public static ConfigEntry<int> MaxPlayers;
    public static ConfigEntry<bool> ScaleFinishLine;
    public static ConfigEntry<bool> UnlockAllCostumes;
    public static ConfigEntry<bool> VersusFreeCostume;
    public static ManualLogSource Log;

    void Awake()
    {
        Log = Logger;
        MaxPlayers = Config.Bind("General", "MaxPlayers", 8,
            new ConfigDescription("Max local players (4-8).", new AcceptableValueRange<int>(4, 8)));
        ScaleFinishLine = Config.Bind("General", "ScaleFinishLine", true,
            "Widen the finish zone when more than 4 players are playing.");
        UnlockAllCostumes = Config.Bind("General", "UnlockAllCostumes", true,
            "Show every costume in character select (your save file is not changed).");
        VersusFreeCostume = Config.Bind("General", "VersusFreeCostume", true,
            "Versus: add a Costume arrow so each player picks any costume (gloves keep the team colour).");
        new Harmony("heaveho.eightplayers").PatchAll(typeof(EightPlayersPlugin).Assembly);
        Log.LogInfo("Loaded, MaxPlayers=" + MaxPlayers.Value);
    }

    bool runsPatched;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.NbMaxPlayers != MaxPlayers.Value) gm.NbMaxPlayers = MaxPlayers.Value;
        if (!runsPatched) runsPatched = PatchRuns();
    }

    // Story/coop worlds have runs per player count (e.g. 1-2 and 3-4).
    // Let the biggest run of each world also accept 5..MaxPlayers players.
    static bool PatchRuns()
    {
        WorldProperties[] worlds;
        try { worlds = GameSystems.ResourceManager != null ? GameSystems.ResourceManager.WorldsProperties : null; }
        catch { return false; }
        if (worlds == null || worlds.Length == 0) return false;
        foreach (var w in worlds)
        {
            if (w == null || w.runs == null || w.runs.Length == 0 || w.TypeName == "MINIGAME") continue;
            RunProperties best = null;
            foreach (var r in w.runs) if (best == null || r.NbPlayerMax > best.NbPlayerMax) best = r;
            if (best.NbPlayerMax >= 4 && best.NbPlayerMax < MaxPlayers.Value)
            {
                Log.LogInfo("World " + w.WorldName + ": run " + best.NbPlayerMin + "-" + best.NbPlayerMax + " -> max " + MaxPlayers.Value);
                best.NbPlayerMax = MaxPlayers.Value;
            }
        }
        return true;
    }
}

// Rewired ships with Player0..Player3 (pads) + Player4 (keyboard).
// Add more pad players before Rewired starts so pads 5-8 get their own player.
[HarmonyPatch(typeof(Rewired.InputManager_Base), "Initialize")]
static class RewiredAddPlayersPatch
{
    static void Prefix(Rewired.InputManager_Base __instance)
    {
        var ud = __instance.userData;
        if (ud == null) return;
        int padTemplate = -1;
        var existing = new HashSet<int>();
        for (int i = 0; i < ud.playerCount; i++)
        {
            var p = ud.GetPlayer(i);
            existing.Add(p.id);
            if (p.name == "Player3") padTemplate = i;
        }
        if (padTemplate < 0) { EightPlayersPlugin.Log.LogWarning("Rewired: Player3 not found, no players added"); return; }
        int pads = 4;
        while (pads < EightPlayersPlugin.MaxPlayers.Value)
        {
            ud.DuplicatePlayer(padTemplate);
            pads++;
        }
        // DuplicatePlayer inserts right after Player3, which shifts the keyboard player (Player4)
        // away from runtime id 4. The game hard-codes id 4 for keyboard, so move the new players to the end.
        var list = Traverse.Create(ud).Field("players").GetValue<List<Rewired.Data.Player_Editor>>();
        var added = list.FindAll(x => !existing.Contains(x.id));
        foreach (var x in added) list.Remove(x);
        list.AddRange(added);
        int n = 5;
        foreach (var x in added)
        {
            Traverse.Create(x).Field("_name").SetValue("Player" + n);
            Traverse.Create(x).Field("_descriptiveName").SetValue("Player " + n);
            n++;
        }
        EightPlayersPlugin.Log.LogInfo("Rewired: added " + added.Count + " pad players");
    }
}

// Character select: clone the 4th menu (and its 3D model) up to MaxPlayers menus.
[HarmonyPatch(typeof(CharacterSelection), "Awake")]
static class SelectionClonePatch
{
    static void Prefix(CharacterSelection __instance) { Clone(__instance); }

    public static void Clone(CharacterSelection __instance)
    {
        var menus = __instance.PlayersSelections;
        int max = EightPlayersPlugin.MaxPlayers.Value;
        if (menus == null || menus.Length != 4 || max <= 4) return;
        var list = new System.Collections.Generic.List<PlayerMenuSelection>(menus);
        var template = menus[3];
        bool wasActive = template.gameObject.activeSelf;
        template.gameObject.SetActive(false); // so clones don't run Awake with the template's model
        for (int i = 4; i < max; i++)
        {
            var go = Object.Instantiate(template.gameObject, template.transform.parent);
            go.name = (__instance is CharacterSelectionVersus ? "SelectionCharacter_Versus" : "SelectionCharacter") + (i + 1);
            go.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + (i - 3));
            var m = go.GetComponent<PlayerMenuSelection>();
            var model = Object.Instantiate(template.CharacterModel.gameObject, template.CharacterModel.transform.parent);
            model.name = "ModelMenu_Selection" + (i + 1);
            m.CharacterModel = model.GetComponent<CharacterPresetTryOn>();
            m.PlayerId = i;
            if (m.InputModule != null && !m.InputModule.transform.IsChildOf(go.transform))
                EightPlayersPlugin.Log.LogWarning("Menu InputModule is outside the menu; menu " + (i + 1) + " shares it");
            list.Add(m);
        }
        template.gameObject.SetActive(wasActive);
        for (int i = 4; i < list.Count; i++) list[i].gameObject.SetActive(wasActive);
        __instance.PlayersSelections = list.ToArray();
        EightPlayersPlugin.Log.LogInfo("Character select: " + list.Count + " menus");
    }
}

// Versus sets up its menus before calling base.Awake, so clone there first.
[HarmonyPatch(typeof(CharacterSelectionVersus), "Awake")]
static class VersusClonePatch
{
    static void Prefix(CharacterSelectionVersus __instance) { SelectionClonePatch.Clone(__instance); }
}

// Versus overrides Start without calling base.Start.
[HarmonyPatch(typeof(CharacterSelectionVersus), "Start")]
static class VersusLayoutPatch
{
    static void Postfix(CharacterSelectionVersus __instance)
    {
        SelectionLayoutPatch.Layout(__instance);
        // the "two teams needed" banner sat on row 2: move it into the gap between the rows
        if (__instance.PlayersSelections.Length > 4 && __instance.WarningText != null)
        {
            var rt = __instance.WarningText.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(rt.anchorMin.x, 0.5f); rt.anchorMax = new Vector2(rt.anchorMax.x, 0.5f);
                rt.pivot = new Vector2(rt.pivot.x, 0.5f);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
                rt.localScale = new Vector3(0.7f, 0.7f, 1f);
            }
        }
    }
}

// Lay the menus out in two rows of 4 at half size, and move/scale each 3D model to match.
[HarmonyPatch(typeof(CharacterSelection), "Start")]
static class SelectionLayoutPatch
{
    public static readonly List<KeyValuePair<Vector3, Vector3>> OrigModels = new List<KeyValuePair<Vector3, Vector3>>();

    static void Postfix(CharacterSelection __instance) { Layout(__instance); }

    public static void Layout(CharacterSelection __instance)
    {
        var menus = __instance.PlayersSelections;
        if (menus == null || menus.Length <= 4) return;
        var cam = Camera.main;
        float camY = cam.transform.position.y, half = cam.orthographicSize;
        int n = menus.Length, cols = (n + 1) / 2;
        float s = 0.5f;
        // original world positions/scales of the 4 shipped models (one per column)
        var colX = new float[4]; var baseY = new float[4]; var baseScale = new Vector3[4];
        OrigModels.Clear();
        for (int c = 0; c < 4; c++)
        {
            var t = menus[c].CharacterModel.transform;
            OrigModels.Add(new KeyValuePair<Vector3, Vector3>(t.position, t.localScale));
            colX[c] = t.position.x; baseY[c] = t.position.y; baseScale[c] = t.localScale;
        }
        for (int i = 0; i < n; i++)
        {
            var rt = (RectTransform)menus[i].transform;
            var size = rt.rect.size;
            int row = i / cols, col = i % cols;
            var a = new Vector2((col + 0.5f) / cols, row == 0 ? 0.75f : 0.25f);
            rt.anchorMin = a; rt.anchorMax = a; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;
            rt.localScale = new Vector3(s, s, 1f);
            // the menu shrinks around its new centre (camY +/- half/2); move the model the same way
            int c4 = Mathf.Min(col, 3);
            float rowCenter = camY + (row == 0 ? half * 0.5f : -half * 0.5f);
            var mt = menus[i].CharacterModel.transform;
            mt.position = new Vector3(colX[c4], rowCenter + (baseY[c4] - camY) * s, mt.position.z);
            mt.localScale = baseScale[c4] * s;
        }
        EightPlayersPlugin.Log.LogInfo("Character select laid out in 2 rows (cam y=" + camY + " ortho=" + half + ")");
    }

    static Rect ScreenRect(RectTransform rt, Camera uiCam)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(uiCam, c[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(uiCam, c[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
}

// The finish line has one balloon per player (4). Add balloons for players 5-8 so Start doesn't crash.
[HarmonyPatch(typeof(Victory), "Start")]
static class VictoryBalloonsPatch
{
    static void Prefix(Victory __instance)
    {
        var b = __instance.Balloons;
        int players = GameManager.Instance != null ? GameManager.Instance.GetPlayers().Count : 0;
        if (b == null || b.Length == 0 || players <= b.Length) return;
        var list = new System.Collections.Generic.List<VictoryBalloon>(b);
        Vector3 step = b.Length > 1 ? (b[1].transform.position - b[0].transform.position) * 0.5f : Vector3.right * 0.5f;
        for (int i = b.Length; i < players; i++)
        {
            var src = b[i % b.Length];
            var c = Object.Instantiate(src.gameObject, src.transform.parent);
            c.transform.position = src.transform.position + step;
            list.Add(c.GetComponent<VictoryBalloon>());
        }
        __instance.Balloons = list.ToArray();
    }
}

// Finish line: widen the victory zone with the number of players (> 4).
[HarmonyPatch(typeof(Victory), "Start")]
static class VictoryScalePatch
{
    static void Postfix(Victory __instance)
    {
        if (!EightPlayersPlugin.ScaleFinishLine.Value) return;
        if (__instance.GetComponent<FinishLineScaler>() == null) __instance.gameObject.AddComponent<FinishLineScaler>();
    }
}

public class FinishLineScaler : MonoBehaviour
{
    struct Orig { public Collider2D c; public Vector2 size; public Vector2 offset; public float radius; public Vector2[] points; }
    readonly System.Collections.Generic.List<Orig> orig = new System.Collections.Generic.List<Orig>();
    int lastCount = -1;
    float nextCheck;

    void Awake()
    {
        foreach (var c in GetComponents<Collider2D>())
        {
            if (!c.isTrigger) continue;
            var o = new Orig { c = c, offset = c.offset };
            var box = c as BoxCollider2D; if (box != null) o.size = box.size;
            var cap = c as CapsuleCollider2D; if (cap != null) o.size = cap.size;
            var cir = c as CircleCollider2D; if (cir != null) o.radius = cir.radius;
            var pol = c as PolygonCollider2D; if (pol != null) o.points = pol.points;
            orig.Add(o);
        }
    }

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.5f;
        int n = GameManager.Instance != null ? GameManager.Instance.GetPlayers().Count : 0;
        if (n == lastCount) return;
        lastCount = n;
        float f = n > 4 ? n / 4f : 1f;   // 8 players -> twice as wide and twice as tall
        foreach (var o in orig) Apply(o, f);
        EightPlayersPlugin.Log.LogInfo("Finish line scaled x" + f + " for " + n + " players");
    }

    static void Apply(Orig o, float f)
    {
        var box = o.c as BoxCollider2D;
        var cap = o.c as CapsuleCollider2D;
        var cir = o.c as CircleCollider2D;
        var pol = o.c as PolygonCollider2D;
        if (box != null || cap != null)
        {
            var size = new Vector2(o.size.x * f, o.size.y * f);
            // grow upward only (players pile up on top of each other), keep the bottom where it was
            var off = new Vector2(o.offset.x, o.offset.y + (size.y - o.size.y) * 0.5f);
            if (box != null) { box.size = size; box.offset = off; } else { cap.size = size; cap.offset = off; }
        }
        else if (cir != null)
        {
            cir.radius = o.radius * f;
            cir.offset = new Vector2(o.offset.x, o.offset.y + o.radius * (f - 1f));
        }
        else if (pol != null)
        {
            var pts = new Vector2[o.points.Length];
            float minY = float.MaxValue, cx = 0;
            foreach (var p in o.points) { if (p.y < minY) minY = p.y; cx += p.x; }
            cx /= o.points.Length;
            for (int i = 0; i < pts.Length; i++)
                pts[i] = new Vector2(cx + (o.points[i].x - cx) * f, minY + (o.points[i].y - minY) * f);
            pol.points = pts;
        }
    }
}

// Tutorial after character select: with 5+ players skip it (the 2-row layout doesn't fit the tutorial bar);
// with <= 4 players in the first 4 slots, put the 4 models back where the game expects them.
[HarmonyPatch(typeof(Tutorial), "StartTuto")]
static class TutorialPatch
{
    static bool Prefix(Tutorial __instance)
    {
        var cs = Object.FindObjectOfType<CharacterSelection>();
        if (cs == null || cs.PlayersSelections == null || cs.PlayersSelections.Length <= 4) return true;
        int players = GameManager.Instance.GetPlayers().Count;
        bool onlyFirstFour = true;
        for (int i = 4; i < cs.PlayersSelections.Length; i++)
            if (cs.PlayersSelections[i].GetCurrentPlayer() != null) onlyFirstFour = false;
        if (players <= 4 && onlyFirstFour && SelectionLayoutPatch.OrigModels.Count == 4)
        {
            for (int i = 0; i < 4; i++)
            {
                var t = cs.PlayersSelections[i].CharacterModel.transform;
                t.position = SelectionLayoutPatch.OrigModels[i].Key;
                t.localScale = SelectionLayoutPatch.OrigModels[i].Value;
            }
            return true;
        }
        try
        {
            AccessTools.Method(typeof(Tutorial), "LoadNextLevel").Invoke(__instance, null);
            EightPlayersPlugin.Log.LogInfo("Tutorial skipped for " + players + " players");
            return false;
        }
        catch (System.Exception e)
        {
            EightPlayersPlugin.Log.LogError("Tutorial skip failed, running normal tutorial: " + e);
            return true;
        }
    }
}


// ---------- All costumes in character select (save file untouched) ----------
static class AllCostumes
{
    static List<string> saved;

    public static void Swap()
    {
        if (!EightPlayersPlugin.UnlockAllCostumes.Value || GameManager.Instance == null) return;
        var data = GameManager.Instance.GetSaveManager().GameSaveData;
        var all = new List<string>();
        foreach (var c in GameManager.Instance.GetCharactersPresets().GetCharacters())
            if (c != null && !string.IsNullOrEmpty(c.Name) && !all.Contains(c.Name)) all.Add(c.Name);
        foreach (var n in data.UnlockedOutfits) if (!all.Contains(n)) all.Add(n);
        saved = data.UnlockedOutfits;
        data.UnlockedOutfits = all;
    }

    public static void Restore()
    {
        if (saved == null) return;
        GameManager.Instance.GetSaveManager().GameSaveData.UnlockedOutfits = saved;
        saved = null;
    }
}

[HarmonyPatch(typeof(PlayerMenuSelection), "FillPresetLists")]
static class FillPresetListsPatch
{
    static void Prefix() { AllCostumes.Swap(); }
    static void Postfix() { AllCostumes.Restore(); }
}

[HarmonyPatch(typeof(PlayerMenuSelectionVersus), "FillPresetLists")]
static class FillPresetListsVersusPatch
{
    static void Prefix() { AllCostumes.Swap(); }
    static void Postfix(PlayerMenuSelectionVersus __instance)
    {
        try { VersusCostume.Fill(__instance); }
        finally { AllCostumes.Restore(); }
    }
}

// ---------- Versus: free costume choice ----------
// Versus normally forces the head by team + seat (only 4 looks per team). We add a Costume arrow
// that applies any costume's head/glasses/face/colour/voice, and re-applies the team's gloves.
static class VersusCostume
{
    public static readonly Dictionary<Player, string> Chosen = new Dictionary<Player, string>();

    public static bool On(PlayerMenuSelection m)
    {
        return m is PlayerMenuSelectionVersus && EightPlayersPlugin.VersusFreeCostume.Value && m.PresetSelection != null;
    }

    // Called from PlayerMenuSelection.Awake prefix, before InitEventSystems/FillPresetLists.
    public static void Inject(PlayerMenuSelectionVersus m)
    {
        if (!EightPlayersPlugin.VersusFreeCostume.Value || m.PresetSelection != null || m.GlassesSelection == null || m.TeamSelection == null) return;
        var src = m.GlassesSelection;
        var go = Object.Instantiate(src.gameObject, src.transform.parent);
        go.name = "ArrowSelectionCostume";
        go.transform.SetSiblingIndex(m.TeamSelection.transform.GetSiblingIndex() + 1);
        // rows are placed by hand: put the costume row right under Team and push the rows below it down one step
        var rows = new List<RectTransform>();
        float teamY = ((RectTransform)m.TeamSelection.transform).anchoredPosition.y;
        foreach (Transform ch in src.transform.parent)
        {
            if (ch.gameObject == go || ch.GetComponent<ArrowSelection>() == null) continue;
            var r = (RectTransform)ch;
            if (r.anchoredPosition.y < teamY - 0.1f) rows.Add(r);
        }
        rows.Sort((a, b) => b.anchoredPosition.y.CompareTo(a.anchoredPosition.y));
        if (rows.Count >= 2)
        {
            float step = rows[0].anchoredPosition.y - rows[1].anchoredPosition.y;
            ((RectTransform)go.transform).anchoredPosition = rows[0].anchoredPosition;
            foreach (var r in rows) r.anchoredPosition = r.anchoredPosition - new Vector2(0f, step);
        }
        var arrow = go.GetComponent<ArrowSelection>();
        for (int i = 0; i < arrow.UpdateOptionEvent.GetPersistentEventCount(); i++)
            arrow.UpdateOptionEvent.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
        arrow.UpdateOptionEvent.AddListener(a => Apply(m, a.Options.Count > 0 ? a.Options[a.Index] : null, true));
        foreach (var loc in go.GetComponentsInChildren<Localization>(true))
            if (loc.LocalizationKey == "Menu_Selection_Glasses") loc.LocalizationKey = "Menu_Selection_Character";
        // vertical navigation: Team <-> Costume <-> (what was below Team)
        var team = m.TeamSelection;
        var below = team.navigation.selectOnDown;
        var nt = team.navigation; nt.mode = UnityEngine.UI.Navigation.Mode.Explicit; nt.selectOnDown = arrow; team.navigation = nt;
        var na = new UnityEngine.UI.Navigation(); na.mode = UnityEngine.UI.Navigation.Mode.Explicit; na.selectOnUp = team; na.selectOnDown = below; arrow.navigation = na;
        if (below != null) { var nb = below.navigation; nb.mode = UnityEngine.UI.Navigation.Mode.Explicit; nb.selectOnUp = arrow; below.navigation = nb; }
        m.PresetSelection = arrow;
    }

    public static void Fill(PlayerMenuSelectionVersus m)
    {
        if (!On(m)) return;
        var names = new List<string>();
        var presets = GameManager.Instance.GetCharactersPresets();
        foreach (var n in GameManager.Instance.GetSaveManager().GameSaveData.UnlockedOutfits)
        {
            var c = presets.GetCharacterPreset(n);
            if (c != null && !names.Contains(c.Name)) names.Add(c.Name);
        }
        names.Sort();
        m.PresetSelection.ClearOptions();
        m.PresetSelection.AddOptions(names);
        m.PresetSelection.SetIsDisabled(names.Count <= 1);
    }

    public static void Apply(PlayerMenuSelection m, string name, bool remember)
    {
        if (string.IsNullOrEmpty(name)) return;
        var player = m.GetCurrentPlayer();
        var preset = GameManager.Instance.GetCharactersPresets().GetCharacterPreset(name);
        if (player == null || preset == null) return;
        var t = Traverse.Create(m);
        t.Method("ApplyPresetToOutfit", new System.Type[] { typeof(CharacterPreset), typeof(bool) }).GetValue(preset, true);
        var team = player.GetCurrentTeam();
        if (team != null) t.Method("ApplyArmPresetToOutfit", new System.Type[] { typeof(ArmsPreset) }).GetValue(team.GetTeamPreset().Arms);
        var outfit = t.Field("currentOutfit").GetValue<Character.Outfit>();
        outfit.IsTeamOutfit = true;
        m.CharacterModel.SetFaceVisible(!outfit.IsHideFace);
        m.CharacterModel.LoadOutfit(outfit);
        player.SetCharacterOutfit(outfit);
        m.ChangePersonality(preset.Personality, false);
        int idx = m.PresetSelection.Options.IndexOf(name);
        if (idx >= 0) { m.PresetSelection.Index = idx; m.PresetSelection.RefreshLocalization(); }
        if (remember) Chosen[player] = name;
    }
}

[HarmonyPatch(typeof(PlayerMenuSelection), "Awake")]
static class VersusInjectPatch
{
    static void Prefix(PlayerMenuSelection __instance)
    {
        var v = __instance as PlayerMenuSelectionVersus;
        if (v != null) VersusCostume.Inject(v);
    }
}

[HarmonyPatch(typeof(PlayerMenuSelectionVersus), "InitEventSystems")]
static class VersusInitPatch
{
    static void Postfix(PlayerMenuSelectionVersus __instance)
    {
        if (VersusCostume.On(__instance)) Traverse.Create(__instance).Method("SetEventSystemOnPreset").GetValue();
    }
}

// Team change (and every return to the Versus menu) resets the head by seat: put the chosen costume back.
[HarmonyPatch(typeof(PlayerMenuSelectionVersus), "ChangeTeamPreset")]
static class VersusTeamPatch
{
    static void Postfix(PlayerMenuSelectionVersus __instance)
    {
        if (!VersusCostume.On(__instance)) return;
        var p = __instance.GetCurrentPlayer();
        string name;
        if (p != null && VersusCostume.Chosen.TryGetValue(p, out name)) VersusCostume.Apply(__instance, name, false);
    }
}
