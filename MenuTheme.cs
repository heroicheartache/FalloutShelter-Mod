using UnityEngine;

namespace VaultMenu
{
    internal sealed class MenuTheme
    {
        public GUIStyle Window { get; private set; }
        public GUIStyle Header { get; private set; }
        public GUIStyle Section { get; private set; }
        public GUIStyle Status { get; private set; }

        private Texture2D _bgTex;
        private bool _initialized;

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }
            _initialized = true;

            _bgTex = CreateSolidTexture(new Color(0.08f, 0.12f, 0.09f, 0.94f));

            Window = new GUIStyle(GUI.skin.window)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(10, 10, 26, 10),
            };
            Window.normal.background = _bgTex;
            Window.onNormal.background = _bgTex;
            Window.normal.textColor = new Color(0.55f, 1f, 0.62f);
            Window.onNormal.textColor = new Color(0.55f, 1f, 0.62f);

            Header = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
            };
            Header.normal.textColor = new Color(0.55f, 1f, 0.62f);

            Section = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(8, 8, 6, 8),
            };

            Status = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
            };
            Status.normal.textColor = new Color(0.82f, 0.95f, 0.84f);
        }

        private static Texture2D CreateSolidTexture(Color color)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
