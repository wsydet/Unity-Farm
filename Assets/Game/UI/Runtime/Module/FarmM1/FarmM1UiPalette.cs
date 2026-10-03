using UnityEngine;

namespace Game.UI
{
    /// <summary>工作台语义色；编辑器资源与动态状态使用同一组对比度。</summary>
    public static class FarmM1UiPalette
    {
        public static readonly Color[] Light = {
            new Color(.965f,.969f,.978f,1), new Color(.997f,.998f,1,1), new Color(.918f,.929f,.949f,1),
            new Color(.16f,.19f,.25f,1), new Color(.38f,.42f,.49f,1), new Color(.035f,.37f,.88f,1),
            new Color(.83f,.90f,1,1), new Color(.42f,.22f,.61f,1), new Color(.10f,.43f,.29f,1),
            new Color(.57f,.34f,.055f,1), new Color(.73f,.17f,.20f,1), new Color(1,.88f,.88f,1)
        };
        public static readonly Color[] Dark = {
            new Color(.135f,.145f,.165f,1), new Color(.20f,.21f,.235f,1), new Color(.095f,.105f,.125f,1),
            new Color(.93f,.94f,.96f,1), new Color(.65f,.68f,.73f,1), new Color(.06f,.44f,.94f,1),
            new Color(.17f,.30f,.48f,1), new Color(.76f,.59f,.96f,1), new Color(.39f,.79f,.61f,1),
            new Color(.96f,.73f,.34f,1), new Color(1,.46f,.47f,1), new Color(.37f,.17f,.20f,1)
        };
        private static Color Get(int index) => Application.isPlaying && FarmAppearanceModule.Instance.IsDark ? Dark[index] : Light[index];
        public static Color Window => Get(0);
        public static Color Surface => Get(1);
        public static Color Inset => Get(2);
        public static Color Ink => Get(3);
        public static Color Muted => Get(4);
        public static Color Accent => Get(5);
        public static Color Selection => Get(6);
        public static Color Code => Get(7);
        public static Color Success => Get(8);
        public static Color Warning => Get(9);
        public static Color Error => Get(10);
        public static Color ErrorSurface => Get(11);

        public static bool TryConvert(Color color, bool dark, out Color converted)
        {
            for (int i = 0; i < Light.Length; i++)
                if (Close(color, Light[i]) || Close(color, Dark[i]))
                { converted = dark ? Dark[i] : Light[i]; return true; }
            converted = color;
            return false;
        }
        private static bool Close(Color a, Color b) => Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)+Mathf.Abs(a.a-b.a) < .004f;
    }
}
