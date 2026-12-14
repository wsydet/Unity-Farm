using UnityEngine;
using UnityEngine.UI;
using Game.Farm;

namespace Game.UI
{
    // A single maskable mesh per card. The left rails join across rows in the scroll view.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FarmBlockGraphic : MaskableGraphic
    {
        public enum Shape { Stack, Hat, Predicate, Cap, Branch }
        [SerializeField] private Shape shape;
        private int nestingDepth;
        private bool receivesBranch;
        public const float EmptyHeight = 46;
        public bool EmptyBranch { get; set; }
        public const float Step = 16;
        public static readonly Color Ink = new Color32(19, 38, 57, 255);
        private static readonly Color Control = new Color32(255, 163, 43, 255);

        public void Present(FarmMethod method, int indent, bool palette)
        {
            bool condition = method == FarmMethod.IfReady || method == FarmMethod.IfEmpty || method == FarmMethod.IfDry;
            var next = palette && condition ? Shape.Predicate
                : method == FarmMethod.EndIf || method == FarmMethod.EndForEach ? Shape.Cap
                : condition || method == FarmMethod.Else || method == FarmMethod.ForEachField ? Shape.Branch
                : Shape.Stack;
            bool inner = !palette && (method == FarmMethod.Else || next == Shape.Cap);
            if (nestingDepth != indent || shape != next || receivesBranch != inner)
            {
                nestingDepth = indent;
                receivesBranch = inner;
                shape = next;
                SetVerticesDirty();
            }
            color = next == Shape.Predicate ? new Color32(68, 212, 174, 255)
                : next == Shape.Branch || next == Shape.Cap ? Control
                : method == FarmMethod.TryStartJob ? new Color32(184, 135, 251, 255)
                : method == FarmMethod.MoveTo ? new Color32(94, 168, 255, 255)
                : method == FarmMethod.ReportStatus ? new Color32(64, 204, 226, 255)
                : new Color32(74, 209, 135, 255);
        }

        public void SetHat(bool function)
        {
            Color next = function ? new Color32(184, 135, 251, 255) : new Color32(255, 196, 39, 255);
            if (shape == Shape.Hat && color == next) return;
            shape = Shape.Hat;
            color = next;
            SetVerticesDirty();
        }

        private static void Strip(VertexHelper mesh, Color tint, float x, float right, float top, float bottom, float topRight, float bottomRight)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, topRight), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottomRight), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, bottom), tint, Vector2.zero);
            mesh.AddTriangle(n, n+1, n+2);
            mesh.AddTriangle(n, n+2, n+3);
        }

        public static string Caption(FarmMethod method)
        {
            switch (method)
            {
                case FarmMethod.IfReady: return "已成熟？";
                case FarmMethod.IfEmpty: return "是空田？";
                case FarmMethod.IfDry: return "缺水？";
                case FarmMethod.ForEachField: return "遍历田地";
                case FarmMethod.TryStartJob: return "调用函数";
                case FarmMethod.Else: return "否则";
                default: return FarmInstructionFormatter.MethodName(method);
            }
        }

        public static float LabelWidth(string label) => Mathf.Clamp(54 + 23 * label.Length, 116, 246);

        public void SetWidth(float width)
        {
            if (Mathf.Approximately(width, bodyWidth)) return;
            bodyWidth = width;
            SetVerticesDirty();
        }

        private float bodyWidth;

        // Sample the same rounded puzzle edge on both sides of a join.
        private static float Socket(float position)
        {
            float d = Mathf.Abs(position-38);
            return 8 * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d-10)/10)));
        }

        private static float Corner(float distance, float radius)
        {
            float d = Mathf.Max(0, radius-distance);
            return radius - Mathf.Sqrt(Mathf.Max(0, radius*radius-d*d));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float x = r.xMin + Step * nestingDepth, y = r.yMax, b = r.yMin;
            float width = Mathf.Min(bodyWidth > 0 ? bodyWidth : r.width, r.xMax-x);
            if (width < 72 || r.height < 12) return;
            for (int i = 0; i < nestingDepth; i++)
            {
                float rail = r.xMin + Step * i;
                Strip(mesh, Control, rail, rail + Step, y, b, y, b);
            }
            if (EmptyBranch)
            {
                Strip(mesh, Control, x, x+Step, b+EmptyHeight, b, b+EmptyHeight, b);
                b += EmptyHeight;
            }
            bool predicate = shape == Shape.Predicate;
            bool hat = shape == Shape.Hat;
            Color edge = Color.Lerp(color, Color.black, .24f);
            float last = 0, top = 0, bottom = 0;
            for (int i = 0; i <= Mathf.CeilToInt(width); i++)
            {
                float u = Mathf.Min(width, i);
                // Keep straight spans as one quad, sample curves in local pixels.
                if (u > (hat ? 108 : 80) && u < width-20) continue;
                float distance = Mathf.Min(u, width-u);
                float corner = Corner(distance, 8);
                float a = y - (receivesBranch && u < Step ? 0 : corner);
                float z = b + (shape == Shape.Branch && u < Step ? 0 : corner);
                if (predicate)
                {
                    // Each edge rises at 60 degrees for a 120-degree interior angle.
                    const float slope = 1.7320508f; // tan(60°)
                    float inset = Mathf.Max(0, (y-b) * .5f - distance * slope);
                    a = y-inset; z = b+inset;
                }
                else
                {
                    if (hat)
                    {
                        float t = Mathf.Clamp01(u/108);
                        a += 15 * 4*t*(1-t);
                    }
                    else a -= Socket(u - (receivesBranch ? Step : 0));
                    z -= Socket(u - (shape == Shape.Branch ? Step : 0));
                }
                if (i > 0)
                {
                    float line = Mathf.Min(2, Mathf.Min(top-bottom, a-z)*.4f);
                    if (shape == Shape.Branch && u <= Step) line = 0;
                    Strip(mesh, color, x+last, x+u, top, bottom+line, a, z+line);
                    Strip(mesh, edge, x+last, x+u, bottom+line, bottom, z+line, z);
                }
                last = u; top = a; bottom = z;
            }
        }
    }
}
