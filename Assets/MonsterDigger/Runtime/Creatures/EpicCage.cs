using Brototo.Monetization;
using MonsterDigger.Exploration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UI = MonsterDigger.WorldMap.WorldMapUi;
using Object = UnityEngine.Object;

namespace MonsterDigger.Creatures
{
    // Only the two cells at the nearby landing are resident. A paid actor leaves
    // this hierarchy before the entrance can be unloaded.
    internal sealed class EpicCage
    {
        private const float Duration = 2f;
        private static readonly Color Gold = new Color32(255,199,66,255);
        private readonly Transform root, door;
        private readonly BoxCollider blocker;
        private readonly RectTransform pad, fill, offer;
        private readonly TMP_Text status;
        private readonly CanvasGroup crest;
        private readonly Material metal;
        private readonly BodyPartDefinition[] parts;
        private readonly string receipt;
        private readonly CreatureLocomotion captive;
        private readonly GravediggerExploration exploration;
        private readonly LaboratoryRevival revival;
        private readonly CreatureArmy army;
        private readonly ArmyCombat combat;
        private readonly ArmySector sector;
        private float charge, opening, checkAfter;
        private bool videoReady;
        private bool attempted, released, onPad;

        internal EpicCage(string id, Vector3 position, BodyPartDefinition[] body, Sprite video,
            GravediggerExploration progress, LaboratoryRevival machine, CreatureArmy team,
            ArmyCombat battle, ArmySector area, MonsterRigBinder template)
        {
            receipt = id;
            parts = body;
            exploration = progress;
            revival = machine;
            army = team;
            combat = battle;
            sector = area;
            root = new GameObject(id).transform;
            root.position = position;
            blocker = root.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(1.86f,2.1f,1.52f);
            blocker.center = Vector3.up;
            var rig = CreatureArmy.CreateRig(template,root,position + Vector3.up*.12f,Quaternion.identity,parts);
            captive = revival.CreateActor(rig);
            captive.creature.rotation = captive.Facing(Vector3.back);

            metal = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var tint = new MaterialPropertyBlock();
            Color iron = new Color32(64,53,79,255);
            Color wood = new Color32(116,66,46,255);
            void Beam(Transform parent, Vector3 center, Vector3 size, Color color)
            {
                var beam = new GameObject("Frame",typeof(MeshFilter),typeof(MeshRenderer));
                beam.transform.SetParent(parent,false);
                beam.transform.localPosition = center;
                beam.transform.localScale = size;
                beam.GetComponent<MeshFilter>().sharedMesh = cube;
                var renderer = beam.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = metal;
                tint.SetColor("_BaseColor",color);
                renderer.SetPropertyBlock(tint);
            }
            Beam(root,new Vector3(0,.04f,0),new Vector3(1.94f,.16f,1.6f),wood);
            for (int side=-1; side<=1; side+=2)
            {
                for (int row=-2; row<=2; row++)
                {
                    bool post = Mathf.Abs(row)==2;
                    var point = new Vector3(side*.85f,row == -2 ? 1f : .91f,row*.34f);
                    Beam(root,point,new Vector3(post ? .15f : .065f,row == -2 ? 2f : 1.82f,post ? .15f : .065f),post ? wood : iron);
                    if (post) Beam(root,point+Vector3.up*(row == -2 ? 1.02f : .88f),Vector3.one*.23f,Gold);
                }
                Beam(root,new Vector3(side*.85f,1.73f,0),new Vector3(.14f,.15f,1.54f),iron);
                Beam(root,new Vector3(0,side < 0 ? 2.03f : 1.73f,side*.68f),new Vector3(1.83f,.105f,.14f),iron);
            }
            door = new GameObject("Portcullis").transform;
            door.SetParent(root,false);
            for (int i=-2; i<=2; i++)
            {
                Beam(root,new Vector3(i*.3f,.87f,.68f),new Vector3(.058f,1.68f,.058f),iron);
                if (i!=0) Beam(door,new Vector3(i*.31f,1.04f,-.68f),new Vector3(.052f,1.96f,.052f),iron);
            }
            Beam(door,new Vector3(0,.28f,-.69f),new Vector3(1.6f,.13f,.12f),Gold);
            var sign = Board("Crest",new Vector3(0,1.94f,.57f),32,new Vector2(286,106));
            crest = sign.gameObject.AddComponent<CanvasGroup>();
            UI.Label(sign,area.forceFont,"EPIC",78,sign.sizeDelta,default).color = Gold;
            pad = Board("Hold for video",new Vector3(0,.078f,-1.52f),90,new Vector2(400,248));
            fill = UI.Picture(pad,"Charge",null,new Vector2(380,228),default).rectTransform;
            fill.GetComponent<Image>().color = new Color32(165,88,11,255);
            fill.pivot = new Vector2(0,.5f);
            fill.anchoredPosition = new Vector2(-190,0);
            fill.localScale = new Vector3(0,1,1);
            offer = UI.Box(pad,"Epic offer",new Vector2(380,112));
            UI.Picture(offer,"Video",video,Vector2.one*102,new Vector2(-114,0));
            UI.Label(offer,area.forceFont,"EPIC",82,new Vector2(246,112),new Vector2(58,0)).color = Gold;
            status = UI.Label(pad,area.forceFont,string.Empty,66,new Vector2(362,98),new Vector2(0,-62));
        }

        private RectTransform Board(string name, Vector3 position, float angle, Vector2 size)
        {
            var board = new GameObject(name,typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();
            board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            board.SetParent(root,false);
            board.sizeDelta = size;
            board.localPosition = position;
            board.localRotation = Quaternion.Euler(angle,0,0);
            board.localScale = Vector3.one*.005f;
            UI.Picture(board,"Trim",null,size).color = Gold;
            UI.Picture(board,"Enamel",null,size-Vector2.one*16).color = new Color32(53,26,71,255);
            return board;
        }

        internal void Tick(Vector3 player, bool idle, FullscreenAds ads, float dt)
        {
            if (released)
            {
                if (opening >= 1f) return;
                opening = Mathf.Min(1,opening+dt*2);
                door.localPosition = Vector3.up * Mathf.SmoothStep(0,2,opening);
                if (opening >= 1) root.gameObject.SetActive(false);
                return;
            }
            Vector3 relative = player - root.position;
            if (relative.sqrMagnitude < 64f)
                captive.StandGuard(root.position+Vector3.back,dt);
            // The crest projects over the far side of the cage in the overhead view.
            // Keep the offer pad at full contrast on approach.
            bool behind = relative.z > .6f && relative.z < 2.8f && Mathf.Abs(relative.x) < 1.18f;
            float opacity = behind ? .08f : 1f;
            if (crest.alpha != opacity)
                crest.alpha = Mathf.MoveTowards(crest.alpha, opacity, dt * 7f);
            Vector3 offset = player - pad.position;
            bool inside = Mathf.Abs(offset.x) <= 1f && Mathf.Abs(offset.z) <= .62f;
            bool fighting = inside && combat.IsEngaged;
            bool full = exploration.Monsters.Count >= exploration.ArmyLimit;
            if (Time.unscaledTime >= checkAfter)
            {
                checkAfter = Time.unscaledTime + .35f;
                videoReady = ads?.RewardedReady == true;
            }
            bool ready = videoReady && exploration.CanReceiveParts;
            if (inside && !onPad) exploration.Analytics?.Offer(receipt, ready && !full && !fighting);
            onPad = inside;
            if (!inside) attempted = false;
            float next = inside && idle && !fighting && !full && ready && !attempted ? charge+dt : 0f;
            if (next != charge)
            {
                charge = next;
                fill.localScale = new Vector3(Mathf.Clamp01(charge/Duration),1,1);
            }
            string message = full ? "FULL" : fighting ? "FIGHT" : !ready ? "NO AD" : attempted ? "RETRY" : string.Empty;
            if (status.text != message)
            {
                status.text = message;
                offer.anchoredPosition = message.Length == 0 ? Vector2.zero : new Vector2(0,35);
            }
            if (charge < Duration || ads == null) return;
            attempted = ads.TryShowRewarded(receipt,Release,null);
            checkAfter = 0f;
        }

        private void Release()
        {
            var record = exploration.ClaimCaptive(receipt,parts);
            if (record == null) return;
            released = true;
            blocker.enabled = false;
            exploration.GetComponent<CemeteryTerritoryStreaming>().InvalidateNavigation();
            pad.gameObject.SetActive(false);
            captive.creature.SetParent(revival.transform,true);
            captive.BeginEscort(false);
            army.Add(record,captive);
            combat.Play(sector.gateBurst,root.position+Vector3.up,sector.gateClip);
        }

        internal void Dispose()
        {
            if (!released) captive.DestroyWalk();
            // Additive scene teardown can destroy the cage before the laboratory is disabled.
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            Object.Destroy(metal);
        }
    }
}
