// ============================================================================
// CHỨC NĂNG: HÌNH HỌC VỆT SONG ĐAO
// ============================================================================
using System;
using System.Collections.Generic;
namespace PaperFight.Realtime
{
    // ---------------- DỮ LIỆU CỦA VỆT SONG ĐAO ----------------
    // Vệt quét dùng cùng các mảnh cho hình và vùng chạm. Vệt phi dùng đường va chạm riêng.
    public struct BladeTrailQuad
    {
        public V2 A, B, C, D;
        public float Alpha, Start, End, TextureStart, TextureEnd;
    }

    public sealed class DualBladeEffect
    {
        public const float Duration = .32f, ThrustLifetime = .50f, CrescentFadeTime = .065f;
        public const float BladeWidth = 99, BladeHeight = 31, BladeDrawTime = .048f;
        public const float SpriteBladeLength = BladeWidth * .82f / 96;
        // Giữ chiều dài dùng để dựng vệt phi, độc lập với kích thước sprite mới.
        public const float BladeLength = 64 * .82f / 96;
        public float VisibleUntil => Skill.Shape == SkillShape.Thrust ? ThrustLifetime : Skill.Stroke + CrescentFadeTime;
        public readonly int Id;
        public readonly Skill Skill;
        public readonly ArenaEvent Hit;
        public V2 Origin;
        public float Age,PlaybackSpeed=1;
        public bool Detached;
        readonly List<BladeTrailQuad> quads = new List<BladeTrailQuad>(96);
        float meshAge = float.NaN;
        V2 meshOrigin;
        internal readonly HashSet<Foe> StruckFoes = new HashSet<Foe>();
        public bool HasCuttingTrail => Skill.Shape == SkillShape.Sweep || Skill.Shape == SkillShape.Ring;

        // Tổng quan: Lấy đúng các mảnh đang hiện để vẽ và kiểm tra va chạm.
        // Luồng xử lý: Dựng lại khi tuổi hoặc vị trí gốc của vệt đổi.
        public IReadOnlyList<BladeTrailQuad> Geometry()
        {
            if (meshAge != Age || meshOrigin.X != Origin.X || meshOrigin.Y != Origin.Y)
            {
                DualBladeGeometry.Build(this, quads);
                meshAge = Age;
                meshOrigin = Origin;
            }
            return quads;
        }
        // Tay ra đòn tăng luân phiên cả khi bắt đầu nhát đầu tiên của combo mới.
        public int ActiveBlade { get; }
        public bool Paired => Skill.Shape == SkillShape.Thrust || Skill.Shape == SkillShape.Ring;
        public bool Draws(int blade)=>Paired||blade==ActiveBlade;
        // Tổng quan: Ghi lại hướng và hình dạng nhát đánh để hiển thị theo thời gian.
        public DualBladeEffect(int id, Skill skill, ArenaEvent hit, V2 origin, int hand)
        {
            Id = id;
            Skill = skill;
            Hit = hit;
            Origin = origin;
            ActiveBlade = hand;
        }
    }
    public static class DualBladeGeometry
    {
        // Tổng quan: Đảo chiều theo số thứ tự nhát. Không cộng số tay vào
        // đòn quét vì tay đã luân phiên, cộng lần nữa sẽ triệt việc đảo chiều.
        static int SweepOrder(DualBladeEffect effect, int blade) =>
            (effect.Hit.SwingSequence >= 0 ? effect.Hit.SwingSequence : effect.Hit.HitIndex) +
            (effect.Skill.Shape == SkillShape.Ring ? blade : 0);

        // Tổng quan: Tính vị trí chuôi và lưỡi theo hướng nhát; hai tay đổi phía khi quét hoặc xoay.
        public static WeaponPose Pose(DualBladeEffect e,float age,int blade)
        {
            float t=Math.Max(0,Math.Min(1,age/e.Skill.Stroke));t=1-(1-t)*(1-t)*(1-t);var aim=e.Hit.Direction.Normalized;var side=new V2(-aim.Y,aim.X)*(blade==0?.06f:-.06f);
            if(e.Skill.Shape==SkillShape.Thrust)
                return new WeaponPose{Hilt=aim*(.06f+.18f*(float)Math.Sin(t*Math.PI))+side,Direction=aim,Length=DualBladeEffect.BladeLength};
            float span=e.Skill.Shape==SkillShape.Ring?360:e.Skill.Arc;
            int sequence = SweepOrder(e, blade);
            if(e.Skill.Shape!=SkillShape.Ring&&age>e.Skill.Stroke)
            {float recovery=Math.Min(1,(age-e.Skill.Stroke)/(DualBladeEffect.Duration-e.Skill.Stroke));t=1-.5f*recovery*recovery*(3-2*recovery);}
            float phase=sequence%2==0?t:1-t;
            float a=(float)Math.Atan2(aim.Y,aim.X)+(-.5f+phase)*span*(float)Math.PI/180;
            var dir=new V2((float)Math.Cos(a),(float)Math.Sin(a));
            return new WeaponPose{Hilt=aim*.10f+side,Direction=dir,Length=DualBladeEffect.SpriteBladeLength};
        }
        // Tổng quan: Lấy đầu lưỡi đao theo tư thế của tay đang xét.
        public static V2 BladeTip(DualBladeEffect e,float age,int blade){var p=Pose(e,age,blade);return e.Origin+p.Hilt+p.Direction*p.Length;}
        // Tổng quan: Giữ đầu vệt trong tầm và góc thực tế của đòn.
        public static V2 Clip(DualBladeEffect e,V2 world)
        {
            var v=world-e.Origin;float r=Math.Min(e.Skill.Reach,v.Length);float a=(float)Math.Atan2(v.Y,v.X),aim=(float)Math.Atan2(e.Hit.Direction.Y,e.Hit.Direction.X);
            if(e.Skill.Shape==SkillShape.Sweep)
            {
                float d=a-aim;while(d>Math.PI)d-=2*(float)Math.PI;while(d<-Math.PI)d+=2*(float)Math.PI;
                float half=e.Skill.Arc*(float)Math.PI/360;d=Math.Max(-half,Math.Min(half,d));a=aim+d;
            }
            var clipped=new V2((float)Math.Cos(a),(float)Math.Sin(a))*r;
            if(e.Skill.Shape==SkillShape.Thrust)
            {
                var forward=e.Hit.Direction.Normalized;var side=new V2(-forward.Y,forward.X);
                float x=Math.Max(0,V2.Dot(clipped,forward)),y=Math.Max(-ArenaBattle.ThrustHalfWidth,Math.Min(ArenaBattle.ThrustHalfWidth,V2.Dot(clipped,side)));
                clipped=forward*x+side*y;
            }
            return e.Origin+clipped;
        }
        // Tổng quan: Tính đầu vệt năng lượng, giới hạn độ dài bằng phạm vi đòn.
        public static V2 EnergyEnd(DualBladeEffect e,float age,int blade)
        {
            var pose=Pose(e,age,blade);var h=pose.Hilt;var dir=pose.Direction;float along=V2.Dot(h,dir);
            // Shorten the energy overhang without cutting the shadow off before the longer physical blade.
            float overhang=e.Skill.Shape==SkillShape.Thrust?ThrustEnergyProfile.DualOverhang:.03f;
            float radius=Math.Min(e.Skill.Reach,Math.Max(e.Skill.Reach*.90f,(h+dir*pose.Length).Length+overhang));
            float length=-along+(float)Math.Sqrt(Math.Max(0,along*along+radius*radius-h.LengthSquared));
            return Clip(e,e.Origin+h+dir*length);
        }
        // Tổng quan: Dựng vệt từ các dải nhỏ, theo nhát và tay cầm đang hoạt động.
        public static void Build(DualBladeEffect e,List<BladeTrailQuad> shapes)
        {
            shapes.Clear();
            if (e.Age < .0001f || e.Age >= e.VisibleUntil)
                return;
            bool thrust = e.Skill.Shape == SkillShape.Thrust;
            float fadeSeconds = thrust ? .18f : DualBladeEffect.CrescentFadeTime;
            float fade = Math.Min(1, (e.VisibleUntil - e.Age) / fadeSeconds);
            float now = Math.Min(e.Skill.Stroke, e.Age);
            for (int blade = 0; blade < 2; blade++)
            {
                if (!e.Draws(blade))
                    continue;
                if (thrust)
                    BuildThrust(e, shapes, blade, now, fade);
                else
                    BuildCrescent(e, shapes, blade, now, fade);
            }
        }

        // Tổng quan: Dựng lưỡi liềm từ nét mảnh đến mảng sáng ôm đầu đao.
        // Luồng xử lý: Bỏ đoạn rút đao từ sau lưng. Khi lưỡi đao đã quay, lần lại phần cung
        // đã quét để tạo đuôi nhọn, thân mở dần và đầu bẻ cong. Không dựng phần cung chưa chém tới.
        static void BuildCrescent(DualBladeEffect effect, List<BladeTrailQuad> shapes, int blade, float now, float fade)
        {
            const int segments = 44;
            float time = Math.Max(0, (now - DualBladeEffect.BladeDrawTime) / (effect.Skill.Stroke - DualBladeEffect.BladeDrawTime));
            float swept = 1 - (1 - time) * (1 - time) * (1 - time);
            if (swept < .001f)
                return;
            bool basic = effect.Skill.Id == "player_basic";
            float length = effect.Skill.Shape == SkillShape.Ring ? .48f : 1;
            float start = Math.Max(0, swept - length);
            float growth = Math.Min(1, (swept - start) / .37f);
            float alpha = fade * Math.Min(1, swept * 13);
            var previous = Edge(0);
            for (int i = 1; i <= segments; i++)
            {
                float u = i / (float)segments;
                var next = Edge(u);
                float before = (i - 1) / (float)segments;
                // Vòng xoay dùng một dải texture cho phần cung còn trên màn hình.
                // Vệt quét thường giữ UV cố định theo góc, để họa tiết không trượt.
                float uvStart = effect.Skill.Shape == SkillShape.Ring ? (swept - start) * before / length : start + (swept - start) * before;
                float uvEnd = effect.Skill.Shape == SkillShape.Ring ? (swept - start) * u / length : start + (swept - start) * u;
                shapes.Add(new BladeTrailQuad
                {
                    A = previous.inner, B = next.inner, C = next.outer, D = previous.outer,
                    Alpha = alpha, Start = before, End = u,
                    TextureStart = uvStart, TextureEnd = uvEnd
                });
                previous = next;
            }

            // Tổng quan: Lấy hai mép tại đúng góc lưỡi đã đi qua. Thân lệch vào trong
            // để thành hình lưỡi liềm, rồi chụm lại ngang đầu đao ở cuối nét.
            (V2 inner, V2 outer) Edge(float u)
            {
                float phase = start + (swept - start) * u;
                float age = effect.Skill.Stroke * (1 - (float)Math.Pow(1 - phase, 1.0 / 3.0));
                var pose = Pose(effect, age, blade);
                var hilt = effect.Origin + pose.Hilt;
                float rise = (float)Math.Pow(Math.Min(1, u / .82f), .84);
                float tip = Math.Max(0, (u - .82f) / .18f);
                float shoulder = rise * Math.Max(0, 1 - tip * tip);
                float ripples = (float)Math.Sin(16 * u + 1.4f) * (float)Math.Sin(Math.PI * u);
                float radius = Math.Max(pose.Length + .14f, effect.Skill.Reach * (basic ? 1.15f : 1.06f));
                float core = radius - .13f * (1 - rise) - (basic ? .29f : .055f) * tip * tip;
                float notch = basic ? .20f * (float)Math.Exp(-Math.Pow((u - .79f) / .047f, 2)) : 0;
                float inner = core - (basic ? .77f : .60f) * shoulder * growth + (.08f * ripples + notch) * growth;
                float outer = core + (basic ? .23f : .17f) * shoulder * growth;
                return (hilt + pose.Direction * inner, hilt + pose.Direction * outer);
            }
        }

        // Tổng quan: Dựng dải thẳng và thu nhọn đầu vệt cho đòn phi.
        static void BuildThrust(DualBladeEffect e,List<BladeTrailQuad> shapes,int blade,float now,float fade)
        {
            var dir=e.Hit.Direction.Normalized;var side=new V2(-dir.Y,dir.X);
            var root=e.Origin+Pose(e,0,blade).Hilt;float low=0,high=0;
            for(int i=0;i<=24;i++)
            {
                float age=now*i/24;var h=e.Origin+Pose(e,age,blade).Hilt;
                low=Math.Min(low,V2.Dot(h-root,dir));high=Math.Max(high,V2.Dot(EnergyEnd(e,age,blade)-root,dir));
            }
            for(int i=0;i<24;i++)
            {
                float a=i/24f,b=(i+1)/24f;
                var p=root+dir*(low+(high-low)*a);var q=root+dir*(low+(high-low)*b);
                var na=side*ThrustEnergyProfile.Width(a,ThrustEnergyProfile.DualWidth)*.5f;
                var nb=side*ThrustEnergyProfile.Width(b,ThrustEnergyProfile.DualWidth)*.5f;
                shapes.Add(new BladeTrailQuad
                {
                    A = Clip(e, p - na), B = Clip(e, q - nb), C = Clip(e, q + nb), D = Clip(e, p + na),
                    Alpha = fade, TextureStart = a, TextureEnd = b
                });
            }
        }
    }
}
