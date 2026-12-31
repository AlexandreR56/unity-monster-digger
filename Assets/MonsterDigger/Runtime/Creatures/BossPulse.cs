using UnityEngine;

namespace MonsterDigger.Creatures
{
    // One telegraph, then a short radial impulse. The ring marks the actual reach.
    internal sealed class BossPulse
    {
        private readonly Transform root;
        private readonly LineRenderer[] strands = new LineRenderer[6];
        private readonly Transform[] bones;
        private readonly string family;
        private float phase;
        private bool released;
        internal readonly float Radius;
        internal readonly int Damage;
        internal bool Active => root.gameObject.activeSelf;

        internal BossPulse(ArmySector sector, Transform actor, string id)
        {
            root = new GameObject("Boss special").transform;
            root.SetParent(actor, true);
            root.localPosition = Vector3.zero;
            family = id;
            (Radius, Damage) = id switch
            {
                "skeleton-king" => (3.15f, 3),
                "murka-frankenstein" => (3.4f, 5),
                "khepra-setek" => (3.65f, 7),
                "sylva-varko" => (3.75f, 8),
                "titan-koro" => (4.3f, 12),
                "ignis-azrak" => (4f, 10),
                _ => (3.65f, 5)
            };
            Color tint = id switch
            {
                "skeleton-king" => new Color(.78f,.51f,1),
                "murka-frankenstein" => new Color(.23f,1,.85f),
                "khepra-setek" => new Color(1,.67f,.18f),
                "titan-koro" => new Color(.37f,.87f,1f),
                "ignis-azrak" => new Color(1,.26f,.08f),
                _ => new Color(.53f,.78f,1)
            };
            for (int i=0;i<strands.Length;i++)
            {
                var line = new GameObject(i == 0 ? "Warning" : "Wave").AddComponent<LineRenderer>();
                line.transform.SetParent(root,false);
                line.sharedMaterial = sector.strikeMaterial;
                line.useWorldSpace = false;
                line.positionCount = i == 0 ? 65 : 33;
                line.widthMultiplier = i == 0 ? .048f : .092f;
                line.startColor = tint;
                line.endColor = Color.Lerp(tint,Color.white,.72f);
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                strands[i] = line;
            }
            if (family == "skeleton-king" && sector.boneSprite != null)
            {
                bones = new Transform[18];
                for (int i=0;i<bones.Length;i++)
                {
                    var r = new GameObject("Orbit").AddComponent<SpriteRenderer>();
                    r.sprite = sector.boneSprite;
                    bones[i] = r.transform;
                    r.transform.SetParent(root,false);
                    r.transform.localScale = Vector3.one * (.6f / r.sprite.bounds.size.x);
                }
            }
            Cancel();
        }

        internal void Cancel()
        {
            phase = 0;
            released = false;
            root.gameObject.SetActive(false);
        }

        internal bool Tick(float dt, Camera camera)
        {
            if (!Active) root.gameObject.SetActive(true);
            phase += dt;
            if (phase >= 2.25f) { Cancel(); return false; }
            root.rotation = Quaternion.identity;
            float wave = Mathf.Clamp01((phase-.9f)/1.35f);
            float reach = Mathf.Lerp(.55f, Radius, Mathf.SmoothStep(0,1,wave*2.7f));
            for (int j=0;j<strands.Length;j++)
            {
                var line = strands[j];
                line.widthMultiplier = (j == 0 ? .042f+.02f*Mathf.Sin(phase*14) : .085f)*(1-wave*wave);
                for (int i=0;i<line.positionCount;i++)
                {
                    float t = i/(line.positionCount-1f);
                    float angle = t*2*Mathf.PI;
                    float r = Radius, y = .085f;
                    if (j != 0)
                    {
                        angle += phase*5 + j*1.257f;
                        switch (family)
                        {
                            case "skeleton-king":
                                y += t*2.65f;
                                r = reach*(.33f+t*.67f);
                                angle += t*4;
                                break;
                            case "murka-frankenstein":
                                angle = j*1.257f + .07f*Mathf.Sin(i*45+phase*47);
                                r = reach*t;
                                y += (1-t)*2.1f+.23f*Mathf.Abs(Mathf.Sin(i*79+phase*39));
                                break;
                            case "khepra-setek":
                                r = reach*(.4f+j*.12f);
                                y += .17f*j+.21f*Mathf.Sin(angle*3+phase*6);
                                break;
                            case "ignis-azrak":
                                r = reach * (1f - .72f * t);
                                angle += t * 1.6f;
                                y += .8f * Mathf.Abs(Mathf.Sin(t * 15f + phase * 7f)) * (1f - t);
                                break;
                            default:
                                angle = j*1.257f+(t-.5f)*.96f+phase*.8f;
                                r = reach*(1-.46f*Mathf.Abs(t-.5f));
                                y += Mathf.Sin(t*Mathf.PI)*1.28f;
                                break;
                        }
                    }
                    line.SetPosition(i,new Vector3(Mathf.Cos(angle)*r,y,Mathf.Sin(angle)*r));
                }
            }
            if (bones != null)
                for (int i=0;i<bones.Length;i++)
                {
                    float t = Mathf.Repeat(i*.056f+phase*.53f,1);
                    float angle = phase*7+i*2.4f;
                    bones[i].localPosition = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*reach*(.34f+t*.66f)
                        + Vector3.up*(.2f+t*2.65f);
                    bones[i].rotation = camera.transform.rotation*Quaternion.Euler(0,0,angle*93);
                }
            if (released || phase < 1.28f) return false;
            released = true;
            return true;
        }
    }
}
