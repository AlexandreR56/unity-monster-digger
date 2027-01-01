using TMPro;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    // Actors turn during the army's LateUpdate, after the health values have been set.
    [DefaultExecutionOrder(400)]
    internal sealed class CombatGauge : MonoBehaviour
    {
        private Transform root, fill, recentDamage, flash, cameraTransform;
        private float previousLife, trailingLife, holdUntil;
        private const float width = .76f, height = .074f;
        private void LateUpdate()
        {
            if (cameraTransform != null) root.rotation = cameraTransform.rotation;
        }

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

        internal static CombatGauge Create(Transform actor, ArmySector sector, bool boss, bool ally, bool player = false)
        {
            var gauge = new GameObject("Vitality").AddComponent<CombatGauge>();
            gauge.Build(actor, sector, boss, ally, player);
            return gauge;
        }

        private void Build(Transform actor, ArmySector sector, bool boss, bool ally, bool player)
        {
            root = transform;
            root.SetParent(actor, false);
            root.localPosition = Vector3.up * (boss ? 1.44f : 1.56f);
            var dark = new Color(.115f, .052f, .13f);
            var color = ally ? new Color(.24f,.94f,.59f) : new Color(.95f,.29f,.19f);
            Transform Layer(string name, float w, float h, Color tint, int order)
            {
                var r = new GameObject(name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(root, false);
                r.sprite = ArmyCombat.SpriteUtility.White;
                r.color = tint;
                r.sortingOrder = 20 + order;
                var size = r.sprite.bounds.size;
                r.transform.localScale = new Vector3(w / size.x, h / size.y, 1);
                return r.transform;
            }
            if (!boss)
            {
                Layer("Shadow",width+.10f,height+.095f,dark,0);
                Layer("Rim",width+.065f,height+.057f,new Color(.65f,.45f,.29f),1);
                Layer("Inset",width+.023f,height+.025f,dark,2);
                if (!player)
                    recentDamage = Layer("Recent damage", width, height, new Color(1f, .84f, .38f), 3);
                fill = Layer("Life",width,height,color,4);
                var shine = Layer("Reflection",width,height*.23f,Color.Lerp(color,Color.white,.52f),5);
                shine.SetParent(fill,false);
                shine.localScale = new Vector3(1,.23f,1);
                shine.localPosition = Vector3.up*.31f;
                if (player)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var edge = Layer("Diamond outline", .133f, .133f, Color.black, 6);
                        var stud = Layer("Finial", .105f, .105f, new Color(1f, .72f, .31f), 7);
                        edge.localPosition = stud.localPosition = Vector3.right * (side * (width * .5f + .045f));
                        edge.localRotation = stud.localRotation = Quaternion.Euler(0, 0, 45);
                    }
                }
            }
            if (!ally)
            {
                var mark = new GameObject("Alert").AddComponent<TextMeshPro>();
                flash = mark.transform;
                flash.SetParent(root,false);
                if (sector.forceFont != null) mark.font = sector.forceFont;
                mark.text = "!";
                mark.fontSize = boss ? 3f : 5f;
                mark.alignment = TextAlignmentOptions.Center;
                mark.color = new Color(1f,.77f,.15f);
                // TMP Mobile switches the outline pass independently of its width.
                mark.fontMaterial.EnableKeyword("OUTLINE_ON");
                mark.outlineColor = new Color32(0, 0, 0, 255);
                mark.outlineWidth = .42f;
                mark.sortingOrder = 28;
                flash.localPosition = Vector3.up*.35f;
            }
            Hide();
        }

        internal void Hide()
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        internal void Show(Camera camera, float fraction, float alert = 0, bool healing = false, bool critical = false)
        {
            if ((fill == null && alert <= 0f) || (critical && Mathf.Repeat(Time.time, .5f) >= .34f))
            {
                Hide();
                return;
            }
            cameraTransform = camera.transform;
            bool opening = !root.gameObject.activeSelf;
            if (opening) root.gameObject.SetActive(true);
            if (fill != null)
            {
                float amount = Mathf.Clamp01(fraction);
                float fullWidth = width / ArmyCombat.SpriteUtility.White.bounds.size.x;
                if (recentDamage != null)
                {
                    if (opening || amount > previousLife)
                        trailingLife = amount;
                    else if (amount < previousLife)
                        holdUntil = Time.time + .11f;
                    else if (Time.time >= holdUntil)
                        trailingLife = Mathf.MoveTowards(trailingLife, amount, 2.4f * Time.deltaTime);
                    previousLife = amount;
                    float lost = trailingLife - amount;
                    recentDamage.localScale = new Vector3(fullWidth * lost, fill.localScale.y, 1);
                    recentDamage.localPosition = Vector3.right * ((amount + lost * .5f - .5f) * width);
                }
                fill.localScale = new Vector3(fullWidth * amount,
                    fill.localScale.y, 1);
                fill.localPosition = Vector3.left * ((1-amount)*width*.5f);
            }
            if (flash == null) { HealSymbols(healing); return; }
            if (flash.gameObject.activeSelf != (alert > 0)) flash.gameObject.SetActive(alert > 0);
            if (alert > 0) flash.localScale = Vector3.one * (1f + .44f * Mathf.Abs(Mathf.Sin(alert*8f)));
        }
    }
}
