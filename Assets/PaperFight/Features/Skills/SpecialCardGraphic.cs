// ============================================================================
// CHỨC NĂNG: VẼ LỬA, SÉT, PHI TIÊU VÀ HOẠT ẢNH VỤ NỔ
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed partial class SpecialCardGraphic : MaskableGraphic
    {
        public SpecialCardEffectKind Kind;
        public float Age, Progress, PreviewScale = 1;
        public bool Aura, LightningGroundOnly;
        public int Pattern;
        static Texture2D blastSheet;
        static Material blueBlast;

        public override Material defaultMaterial
        {
            get
            {
                if (Aura || Kind != SpecialCardEffectKind.Blast)
                    return base.defaultMaterial;
                if (!blueBlast && Resources.Load<Shader>("Realtime/VFX/BlueBlast") is Shader shader)
                    blueBlast = new Material(shader);
                return blueBlast ? blueBlast : base.defaultMaterial;
            }
        }

        // Tổng quan: Lấy sheet sáu khung màu của vụ nổ. Các nét còn lại dùng lưới tự vẽ.
        public override Texture mainTexture => !Aura && Kind == SpecialCardEffectKind.Blast
            ? blastSheet ??= Resources.Load<Texture2D>("Realtime/VFX/triple-burst-frames") : base.mainTexture;

        // Tổng quan: Tái tạo hình theo tuổi hiệu ứng và đúng loại vật thể.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Aura)
            {
                DrawAura(vh);
                return;
            }
            switch (Kind)
            {
                case SpecialCardEffectKind.Lightning:
                    if (LightningGroundOnly) DrawLightningGround(vh);
                    else DrawLightning(vh);
                    break;
                case SpecialCardEffectKind.Shuriken: DrawShuriken(vh); break;
                case SpecialCardEffectKind.Bomb: DrawBomb(vh); break;
                case SpecialCardEffectKind.Blast: DrawBlast(vh); break;
                case SpecialCardEffectKind.RapidCut: DrawRapidCut(vh); break;
                case SpecialCardEffectKind.BladeRain: DrawBladeRain(vh); break;
            }
        }

        // ---------------- LỬA VÀ TIA SÉT ----------------
        // Tổng quan: Vẽ một vầng chuyển động uốn từ trên mũ trùm xuống hai bên thân.
        void DrawAura(VertexHelper vh)
        {
            Disc(vh, new Vector2(0, 16) * PreviewScale, new Vector2(82, 44) * PreviewScale,
                new Color(.12f, .88f, 1, .22f * Progress), Color.clear);
            const int segments = 40;
            int first = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float envelope = Mathf.Sin(Mathf.PI * u);
                float rise = Mathf.Pow(.5f + .5f * Mathf.Sin(u * 25 - Age * 7), 2.3f);
                float curl = Mathf.Sin(u * 13 + Age * 4.7f);
                float x = Mathf.Lerp(-79, 79, u);
                float arch = -66 + 82 * Mathf.Pow(Mathf.Max(0, envelope), .72f) + Mathf.Sin(Age * 4) * 2.1f;
                float height = (10 + rise * 31 + curl * 5) * envelope;
                float a = Progress * Mathf.Pow(Mathf.Max(0, envelope), .65f);
                vh.AddVert(new Vector2(x, arch - 7 * envelope) * PreviewScale, new Color(.08f, .36f, .68f, 0), Vector2.zero);
                vh.AddVert(new Vector2(x, arch + 2) * PreviewScale, new Color(.24f, .88f, 1, a * .52f), Vector2.zero);
                vh.AddVert(new Vector2(x + curl * 3, arch + 5 + height * .23f) * PreviewScale, new Color(.57f, 1, .99f, a * .80f), Vector2.zero);
                vh.AddVert(new Vector2(x + curl * 12, arch + height + 4) * PreviewScale, new Color(.19f, .67f, 1, 0), Vector2.zero);
                if (i == 0)
                    continue;
                int n = first + (i - 1) * 4;
                for (int k = 0; k < 3; k++)
                {
                    int p = n + k;
                    vh.AddTriangle(p, p + 4, p + 5);
                    vh.AddTriangle(p, p + 5, p + 1);
                }
            }
        }

        // Tổng quan: Vẽ riêng vệt nứt và quầng chớp trên sàn, bên dưới tường.
        void DrawLightningGround(VertexHelper vh)
        {
            if (PreviewScale <= 0)
                return;
            float glow = Mathf.Clamp01(1 - Progress * 2.6f);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.399963f + Pattern * .45f;
                var direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .47f);
                var elbow = direction * (26 + 21 * Variation(i));
                var tip = (elbow + direction * 36 + new Vector2(direction.y, -direction.x) * 9) * PreviewScale;
                elbow *= PreviewScale;
                InkMesh.Line(vh, Vector2.zero, elbow, new Color(.04f, .13f, .26f, .86f * (1 - Progress)), 1.8f);
                InkMesh.Line(vh, elbow, tip, new Color(.05f, .20f, .39f, .70f * (1 - Progress)), .9f);
                InkMesh.Line(vh, elbow, tip * .69f + new Vector2(-direction.y, direction.x) * (9 * PreviewScale), new Color(.12f, .46f, .64f, .49f * (1 - Progress)), .65f);
            }
            Disc(vh, Vector2.zero, new Vector2(101, 41) * PreviewScale, new Color(.45f, 1, 1, glow * .83f), Color.clear);
        }

        // Tổng quan: Vẽ thân và các nhánh sét trên lớp hiệu ứng phía trên tường.
        void DrawLightning(VertexHelper vh)
        {
            float glow = Mathf.Clamp01(1 - Progress * 2.6f);
            if (glow <= 0)
                return;
            int flicker = Mathf.FloorToInt(Progress * 9);
            var previous = Vector2.zero;
            for (int j = 1; j <= 13; j++)
            {
                float t = j / 13f;
                float zig = (Variation(j + flicker * 13) - .5f) * 75 * Mathf.Sin(Mathf.PI * t);
                var point = new Vector2(t * 64 + zig, t * 322);
                float width = Mathf.Lerp(9, .9f, t) * (.58f + Variation(j + 14));
                InkMesh.Line(vh, previous, point, new Color(.06f, .41f, 1, glow * .26f), width * 2.85f);
                InkMesh.Line(vh, previous, point, new Color(.17f, .90f, 1, glow * .83f), width);
                InkMesh.Line(vh, previous, point, new Color(.90f, 1, 1, glow), width * .31f);
                if (j % 2 == 1)
                {
                    var branch = point + new Vector2((Variation(j + 91) - .5f) * 138, 24);
                    var fork = branch + new Vector2((Variation(j + 176) - .5f) * 58, 37);
                    InkMesh.Line(vh, point, branch, new Color(.36f, .82f, 1, glow * .75f), width * .44f);
                    InkMesh.Line(vh, branch, fork, new Color(.68f, .98f, 1, glow * .56f), width * .19f);
                }
                previous = point;
            }
        }

        float Variation(int i) => Mathf.Repeat(Mathf.Sin(i * 127.1f + Pattern * 31.71f) * 43758.55f, 1);

        // ---------------- PHI TIÊU VÀ HOẠT ẢNH BOM ----------------
        // Tổng quan: Vẽ cánh thép cong, lõi tối và đường xanh trên phi tiêu quay.
        void DrawShuriken(VertexHelper vh)
        {
            float time = Age * 11f;
            Disc(vh, Vector2.zero, Vector2.one * (75 * PreviewScale), new Color(.11f, .63f, .94f, .20f), Color.clear);
            for (int i = 0; i < 4; i++)
            {
                float angle = time + i * Mathf.PI * .5f;
                var front = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * PreviewScale;
                var side = new Vector2(-front.y, front.x);
                var inner = front * 10 - side * 9;
                var shoulder = front * 40 - side * 27;
                var tip = front * 65 + side * 10;
                var trailing = front * 24 + side * 16;
                InkMesh.Quad(vh, inner, shoulder, tip, trailing, new Color(.07f, .22f, .32f));
                InkMesh.Quad(vh, inner, front * 35 - side * 17, tip, trailing, new Color(.30f, .62f, .73f));
                InkMesh.Line(vh, shoulder, tip, new Color(.81f, .97f, 1), 1.7f * PreviewScale);
                InkMesh.Line(vh, trailing, tip, new Color(.38f, .95f, 1), 1.2f * PreviewScale);
            }
            Disc(vh, Vector2.zero, Vector2.one * (14 * PreviewScale), new Color(.06f, .15f, .24f), new Color(.28f, .75f, .78f));
            Disc(vh, Vector2.zero, Vector2.one * (6 * PreviewScale), new Color(.51f, 1, .93f), new Color(.07f, .33f, .38f));
        }

        // Tổng quan: Vẽ viên bom đang bay với lõi sáng và ngòi nhấp nháy.
        void DrawBomb(VertexHelper vh)
        {
            Disc(vh, Vector2.zero, Vector2.one * 13, new Color(.39f, .36f, .40f), new Color(.065f, .045f, .08f));
            Disc(vh, new Vector2(5, 10), Vector2.one * (4.5f + 2 * Mathf.Sin(Age * 57)), new Color(1, .95f, .66f), new Color(1, .36f, .12f, .4f));
        }

        // Tổng quan: Chọn một trong sáu khung từ lúc chớp đến lúc tàn lửa.
        // Luồng xử lý: Cắt ngang 3 cột và 2 hàng bằng UV trên cùng một texture.
        void DrawBlast(VertexHelper vh)
        {
            int frame = Mathf.Min(5, Mathf.FloorToInt(Progress * 6));
            float x = (frame % 3) / 3f, y = (1 - frame / 3) / 2f;
            const float inset = .0016f;
            var tint = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.80f, 1, Progress)));
            float size = (PreviewScale == 1 ? 194 : 151 * PreviewScale);
            float angle = (Variation(7) - .5f) * 1.6f;
            var right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (size * Mathf.Lerp(.86f, 1.15f, Variation(8)));
            var up = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * (size * Mathf.Lerp(.75f, 1.13f, Variation(9)));
            var center = new Vector2(0, 7 * PreviewScale);
            vh.AddVert(center - right - up, tint, new Vector2(x + inset, y + inset));
            vh.AddVert(center + right - up, tint, new Vector2(x + 1f / 3 - inset, y + inset));
            vh.AddVert(center + right + up, tint, new Vector2(x + 1f / 3 - inset, y + .5f - inset));
            vh.AddVert(center - right + up, tint, new Vector2(x + inset, y + .5f - inset));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }

        // Tổng quan: Tô từ tâm ra viền để tạo ánh sáng, khói mềm và lõi kim loại.
        static void Disc(VertexHelper vh, Vector2 center, Vector2 radius, Color inner, Color edge)
        {
            const int segments = 26;
            int first = vh.currentVertCount;
            vh.AddVert(center, inner, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float a = i * 2 * Mathf.PI / segments;
                vh.AddVert(center + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y), edge, Vector2.zero);
                if (i > 0) vh.AddTriangle(first, first + i, first + i + 1);
            }
        }
    }
}
