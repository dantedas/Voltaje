using UnityEngine;
using UnityEngine.UI;

namespace Voltaje
{
    /// Reticula del centro: cada tipo de arma tiene la suya y se abre con la dispersion real del disparo.
    public class Reticle : MaskableGraphic
    {
        public enum Type { None, Dot, Rifle, Smg, Heavy, Pistol, Shotgun, Precise, Rocket, Lob, Beam }
        public Type type; float open, thick = 3, shown = -1; Type last;
        static readonly Color Dark = new Color(0, 0, 0, .62f);

        public static Type Of(WeaponDef d)
        {
            if (d.slot == 2 || d.slot == 3 && d.kind != Kind.Throw || d.killer && d.kind == Kind.Melee) return Type.Dot; if (d.slot == 3) return Type.Lob;
            if (d.pellets > 1) return Type.Shotgun; if (d.boom == Boom.Blast) return d.projGrav > 0 ? Type.Lob : Type.Rocket; if (d.id == "soplete") return Type.Beam; if (d.kind == Kind.Shot || d.scope || d.charge > 0 || d.near >= 80) return Type.Precise;
            if (d.slot == 1) return d.auto ? Type.Smg : Type.Pistol; return d.mag >= 80 ? Type.Heavy : d.rpm >= 950 ? Type.Smg : Type.Rifle;
        }

        /// radius: apertura en unidades del lienzo.
        public void Show(Type t, float radius, float dt)
        {
            type = t; open = shown < 0 || t != last ? radius : Mathf.Lerp(open, radius, 1 - Mathf.Exp(-22 * dt)); last = t; if (Mathf.Abs(open - shown) > .15f || t != drawn) { shown = open; drawn = t; SetVerticesDirty(); }
        }
        Type drawn = (Type)99;

        VertexHelper vh;
        protected override void OnPopulateMesh(VertexHelper h)
        {
            h.Clear(); vh = h; if (type == Type.None) return; for (int pass = 0; pass < 2; pass++) { grow = pass == 0 ? 1.6f : 0; ink = pass == 0 ? Dark : color; Shape(); }
        }
        float grow; Color ink;

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { int i = vh.currentVertCount; var v = UIVertex.simpleVert; v.color = ink; foreach (var q in new[] { a, b, c, d }) { v.position = q; vh.AddVert(v); } vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3); }
        void Bar(Vector2 at, Vector2 size) { float x = size.x / 2 + grow, y = size.y / 2 + grow; Quad(at + new Vector2(-x, -y), at + new Vector2(-x, y), at + new Vector2(x, y), at + new Vector2(x, -y)); }
        void Dot(float r) => Arc(0, r, 0, 360, 20);
        /// Trozo de anillo entre dos radios, en grados.
        void Arc(float r0, float r1, float from, float to, int n)
        {
            r0 = Mathf.Max(0, r0 - grow); r1 += grow; if (to - from < 360) { float e = grow / Mathf.Max(8, r1) * Mathf.Rad2Deg; from -= e; to += e; }
            Vector2 P(float r, float a) => new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r; for (int i = 0; i < n; i++) { float a = Mathf.Lerp(from, to, (float)i / n), b = Mathf.Lerp(from, to, (i + 1f) / n); Quad(P(r0, a), P(r1, a), P(r1, b), P(r0, b)); }
        }
        void Cross(float gap, float len, float w, bool top = true) { float o = gap + len / 2; Bar(new Vector2(-o, 0), new Vector2(len, w)); Bar(new Vector2(o, 0), new Vector2(len, w)); Bar(new Vector2(0, -o), new Vector2(w, len)); if (top) Bar(new Vector2(0, o), new Vector2(w, len)); }

        void Shape()
        {
            switch (type)
            {
                case Type.Dot: Dot(3); break;
                case Type.Rifle: Cross(Mathf.Max(7, open), 13, thick); Dot(2); break;
                case Type.Smg: Cross(Mathf.Max(8, open), 8, thick); Dot(2); break;
                case Type.Heavy: Cross(Mathf.Max(10, open), 18, 4, false); Dot(2.6f); break;
                case Type.Pistol: Cross(Mathf.Max(5, open), 6, thick); Dot(2); break;
                case Type.Shotgun: { float r = Mathf.Max(16, open); for (int i = 0; i < 4; i++) Arc(r - 1.7f, r + 1.7f, i * 90 + 16, i * 90 + 74, 14); Dot(2.6f); break; }
                case Type.Precise: { float g = Mathf.Max(9, open); Bar(new Vector2(-g - 5, 0), new Vector2(10, 2.4f)); Bar(new Vector2(g + 5, 0), new Vector2(10, 2.4f)); Dot(2.6f); break; }
                case Type.Rocket: { for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) { Bar(new Vector2(x * 17, y * 21.5f), new Vector2(11, thick)); Bar(new Vector2(x * 21.5f, y * 17), new Vector2(thick, 11)); } Dot(3); break; }
                case Type.Lob: Arc(18.5f, 21.5f, 200, 340, 22); Bar(new Vector2(0, -31), new Vector2(12, 2.6f)); Bar(new Vector2(0, -41), new Vector2(7, 2.6f)); Dot(2.6f); break;
                case Type.Beam: Arc(9.4f, 12, 0, 360, 28); Dot(2); break;
            }
        }
    }
}