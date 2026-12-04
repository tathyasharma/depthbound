using UnityEngine;

namespace Depthbound
{
    /// <summary>IMGUI overlay: stats bar on top, message log at the bottom, game over panel.</summary>
    public class DungeonHud : MonoBehaviour
    {
        public DungeonView View;
        GUIStyle style;

        void OnGUI()
        {
            if (View == null || View.Game == null) return;
            var g = View.Game;
            float s = Screen.height / 1080f;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false };

            float pad = 20f * s;

            // Top bar: HP bar plus stats.
            float barW = 320f * s, barH = 26f * s;
            Fill(new Rect(pad, pad, barW, barH), new Color(1f, 1f, 1f, 0.12f));
            float hpFrac = Mathf.Clamp01((float)g.Player.Hp / g.Player.MaxHp);
            Color hpColor = Color.Lerp(new Color(0.9f, 0.2f, 0.25f), new Color(0.3f, 0.9f, 0.45f), hpFrac);
            Fill(new Rect(pad, pad, barW * hpFrac, barH), hpColor);
            Label(new Rect(pad + 10f * s, pad, barW, barH), "HP " + Mathf.Max(0, g.Player.Hp) + " / " + g.Player.MaxHp, 20, s, Color.white, TextAnchor.MiddleLeft);

            string stats = "Depth " + g.Depth + "    Level " + g.Level + " (" + g.Xp + "/" + g.XpToNextLevel + " xp)    ATK " + g.Player.Attack +
                           "  DEF " + g.Player.Defense + "    Kills " + g.Kills + "    Turn " + g.Turn;
            Label(new Rect(pad + barW + 24f * s, pad, Screen.width, barH), stats, 22, s, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft);

            // Bottom: message log, newest last and brightest.
            float lineH = 28f * s;
            float y = Screen.height - pad - lineH * g.Log.Count;
            for (int i = 0; i < g.Log.Count; i++)
            {
                float alpha = Mathf.Lerp(0.35f, 1f, (i + 1f) / g.Log.Count);
                Label(new Rect(pad, y + i * lineH, Screen.width, lineH), g.Log[i], 22, s, new Color(0.95f, 0.9f, 0.8f, alpha), TextAnchor.MiddleLeft);
            }

            Label(new Rect(0f, Screen.height - pad - lineH, Screen.width - pad, lineH),
                "Arrows/WASD move or attack    Space wait    Enter descend", 18, s, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleRight);

            if (g.IsOver)
            {
                Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
                Label(new Rect(0f, Screen.height * 0.32f, Screen.width, 120f * s), "YOU DIED", 96, s, new Color(0.9f, 0.25f, 0.25f), TextAnchor.MiddleCenter);
                Label(new Rect(0f, Screen.height * 0.46f, Screen.width, 60f * s),
                    "Depth " + g.Depth + "    Level " + g.Level + "    Kills " + g.Kills + "    Score " + g.Score, 34, s, Color.white, TextAnchor.MiddleCenter);
                Label(new Rect(0f, Screen.height * 0.56f, Screen.width, 60f * s), "Press R to start a new run", 30, s, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter);
            }
        }

        void Label(Rect r, string text, int size, float s, Color color, TextAnchor anchor)
        {
            style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s));
            style.alignment = anchor;
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.7f);
            GUI.Label(new Rect(r.x + 2f * s, r.y + 2f * s, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
