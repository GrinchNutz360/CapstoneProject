using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Money : MonoBehaviour
{
    public int total;
    public int goal = 12000;

    [Header("Bank app UI")]
    public GameObject bankPanel;       // starts disabled
    public TMP_Text balanceText;       // "$712 / $12,000"
    public Slider progressBar;         // optional, Interactable off
    public Transform logContent;       // ScrollView > Viewport > Content
    public TMP_Text rowPrefab;         // a prefab ASSET, not a scene object
    public int maxRows = 30;
    public Color gainColor = new Color(0.4f, 1f, 0.4f);
    public Color lossColor = new Color(1f, 0.4f, 0.4f);

    readonly List<TMP_Text> rows = new List<TMP_Text>();

    void Start()
    {
        if (bankPanel != null) bankPanel.SetActive(false);
        Refresh();
    }

    public void Add(int amount, string reason)
    {
        total += amount;
        Log(amount, reason);
        Refresh();
    }

    // returns false if you can't afford it, so the caller can play a "denied" sound
    public bool Spend(int amount, string reason)
    {
        if (total < amount) return false;
        total -= amount;
        Log(-amount, reason);
        Refresh();
        return true;
    }

    public void Open() { if (bankPanel != null) bankPanel.SetActive(true); }
    public void Close() { if (bankPanel != null) bankPanel.SetActive(false); }

    void Log(int amount, string reason)
    {
        if (rowPrefab == null || logContent == null) return;

        var row = Instantiate(rowPrefab, logContent);
        string sign = amount >= 0 ? "+" : "-";
        row.text = sign + " " + Mathf.Abs(amount).ToString("N0", CultureInfo.InvariantCulture) + ": " + reason;
        row.color = amount >= 0 ? gainColor : lossColor;
        row.transform.SetAsFirstSibling();        // newest on top
        rows.Insert(0, row);

        while (rows.Count > maxRows)
        {
            Destroy(rows[rows.Count - 1].gameObject);
            rows.RemoveAt(rows.Count - 1);
        }
    }

    void Refresh()
    {
        if (balanceText != null)
            balanceText.text = "$" + total.ToString("N0", CultureInfo.InvariantCulture) +
                               " / $" + goal.ToString("N0", CultureInfo.InvariantCulture);
        if (progressBar != null)
            progressBar.value = Mathf.Clamp01((float)total / goal);
    }
}