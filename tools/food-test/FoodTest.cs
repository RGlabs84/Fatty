// Test only: runs Fatty's own food scan on a dedicated server (no window, no player), the way a player's spawn would, then quits.
// The result is Fatty's own file, BepInEx/config/Fatty_FoodData.json; food-test.sh compares it. Everything by reflection, so any Fatty version works.
using System; using System.Collections; using System.Reflection; using BepInEx; using UnityEngine;

[BepInPlugin("fatty.foodtest", "FoodTest", "1.0.0")]
[BepInDependency("wubarrk.fatty")]
public class FoodTest : BaseUnityPlugin
{
    private float _at; private bool _started;
    private void Update()
    {
        if (_started || ZNetScene.instance == null || ObjectDB.instance == null || ObjectDB.instance.m_items.Count == 0) return;
        if (_at == 0f) { _at = Time.realtimeSinceStartup + 5f; return; }
        if (Time.realtimeSinceStartup < _at) return;
        _started = true; StartCoroutine(Run());
    }
    private IEnumerator Run()
    {
        const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        Type scanner = null; foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) if (a.GetName().Name == "Fatty") scanner = a.GetType("Fatty.Scanners.FoodScanner");
        bool before = (bool)scanner.GetProperty("ScanComplete", F).GetValue(null);
        Logger.LogMessage($"FOODTEST Fatty {scanner.Assembly.GetName().Version}, {ObjectDB.instance.m_items.Count} items, scanned by itself: {before}");
        scanner.GetField("_hasScanned", F).SetValue(null, false);
        yield return StartCoroutine((IEnumerator)scanner.GetMethod("ScanRoutine", F).Invoke(null, null));
        Logger.LogMessage($"FOODTEST done, complete: {scanner.GetProperty("ScanComplete", F).GetValue(null)}");
        yield return new WaitForSeconds(1f); Application.Quit();
    }
}
