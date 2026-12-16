using TMPro;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed class CombatGauge
    {
        private readonly Transform root, fill, flash;
        private readonly float width, height;
        private readonly bool crowned;
        private Transform[] crosses;

        private void HealSymbols(bool active)
        {
            if (crosses == null)
            {
                if (!active) return;
                crosses = new Transform[3];
                for (int i = 0; i < crosses.Length; i++)
                {
                    var symbol = new GameObject("Healing").transform;
                    symbol.SetParent(root, false);
                    crosses[i] = symbol;
                    for (int j = 0; j < 2; j++)
                    {
                        var bar = new GameObject("Plus").AddComponent<SpriteRenderer>();
                        bar.transform.SetParent(symbol, false);
                        bar.sprite = ArmyCombat.SpriteUtility.White;
                        bar.transform.localScale = new Vector3(.20f,.065f,1) / bar.sprite.bounds.size.x;
                        bar.transform.localRotation = Quaternion.Euler(0,0,90*j);
                        bar.sortingOrder = 28;
                        bar.color = new Color(.22f,1f,.42f);
                    }
                }
            }
            for (int i = 0; i < crosses.Length; i++)
            {
                var symbol = crosses[i];
                if (symbol.gameObject.activeSelf != active) symbol.gameObject.SetActive(active);
                if (!active) continue;
                float t = Mathf.Repeat(Time.time * .72f + i / 3f + root.GetEntityId().GetHashCode() % 17 * .05f, 1);
                symbol.localPosition = new Vector3((i - 1) * .38f + .07f*Mathf.Sin(6*t), -1.12f + .91f*t, 0);
                symbol.localScale = Vector3.one * Mathf.Sin(Mathf.PI * t);
            }
        }

        internal CombatGauge(Transform actor, ArmySector sector, bool boss, bool ally)
        {
            crowned = boss;
            root = new GameObject("Vitality").transform;
            root.SetParent(actor, false);
            root.localPosition = Vector3.up * (boss ? 1.9f : 1.56f);
            width = boss ? 1.22f : .76f;
            height = boss ? .097f : .074f;
            var brass = new Color(1f, .72f, .31f);
            var dark = new Color(.115f, .052f, .13f);
            var color = ally ? new Color(.24f,.94f,.59f) : boss ? new Color(.95f,.12f,.33f) : new Color(.95f,.29f,.19f);
            Transform Layer(string name, float w, float h, Color tint, int order, Sprite icon = null)
            {
                var r = new GameObject(name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(root, false);
                r.sprite = icon != null ? icon : ArmyCombat.SpriteUtility.White;
                r.color = tint;
                r.sortingOrder = 20 + order;
                var size = r.sprite.bounds.size;
                r.transform.localScale = new Vector3(w / size.x, h / size.y, 1);
                return r.transform;
            }
            Layer("Shadow",width+.10f,height+.095f,dark,0);
            Layer("Rim",width+.065f,height+.057f,boss ? brass : new Color(.65f,.45f,.29f),1);
            Layer("Inset",width+.023f,height+.025f,dark,2);
            fill = Layer("Life",width,height,color,3);
            var shine = Layer("Reflection",width,height*.23f,Color.Lerp(color,Color.white,.52f),4);
            shine.SetParent(fill,false);
            shine.localScale = new Vector3(1,.23f,1);
            shine.localPosition = Vector3.up*.31f;
            for (int i = -1; i <= 1; i += 2)
            {
                var stud = Layer("Finial",.105f,.105f,brass,5);
                stud.localPosition = Vector3.right * (i*(width*.5f+.045f));
                stud.localRotation = Quaternion.Euler(0,0,45);
            }
            if (boss)
            {
                Layer("Crown",.33f,.33f,Color.white,6,sector.bossIcon).localPosition = Vector3.left*(width*.5f+.08f);
                for (int i = 1; i < 4; i++)
                    Layer("Quarter",.014f,height,dark,5).localPosition = Vector3.right*width*(i*.25f-.5f);
            }
            if (!ally)
            {
                var mark = new GameObject("Alert").AddComponent<TextMeshPro>();
                flash = mark.transform;
                flash.SetParent(root,false);
                if (sector.forceFont != null) mark.font = sector.forceFont;
                mark.text = "!";
                mark.fontSize = 5;
                mark.alignment = TextAlignmentOptions.Center;
                mark.color = new Color(1f,.77f,.15f);
                // TMP Mobile switches the outline pass independently of its width.
                mark.fontMaterial.EnableKeyword("OUTLINE_ON");
                mark.outlineColor = new Color32(0, 0, 0, 255);
                mark.outlineWidth = .55f;
                mark.sortingOrder = 28;
                flash.localPosition = Vector3.up*.35f;
            }
            Hide();
        }

        internal void Hide() => root.gameObject.SetActive(false);

        internal void Show(Camera camera, float fraction, float alert = 0, bool healing = false)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            root.rotation = camera.transform.rotation;
            if (crowned)
            {
                root.localPosition = Vector3.up*1.78f;
                Vector3 screen = camera.WorldToViewportPoint(root.position);
                if (screen.z > 0 && screen.y > .835f && screen.y < 1.28f)
                {
                    screen.y = .835f;
                    root.position = camera.ViewportToWorldPoint(screen);
                }
            }
            float amount = Mathf.Clamp01(fraction);
            fill.localScale = new Vector3(width * amount / ArmyCombat.SpriteUtility.White.bounds.size.x,
                fill.localScale.y, 1);
            fill.localPosition = Vector3.left * ((1-amount)*width*.5f);
            if (flash == null) { HealSymbols(healing); return; }
            if (flash.gameObject.activeSelf != (alert > 0)) flash.gameObject.SetActive(alert > 0);
            if (alert > 0) flash.localScale = Vector3.one * (1f + .44f * Mathf.Abs(Mathf.Sin(alert*8f)));
        }
    }
}
