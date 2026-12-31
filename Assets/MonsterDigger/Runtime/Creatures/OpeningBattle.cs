using UnityEngine;
using MonsterDigger.Exploration;
using UnityEngine.InputSystem;

namespace MonsterDigger.Creatures
{
    // A short, non-interactive tableau. These actors never participate in real encounters.
    public sealed partial class LaboratoryController
    {
        private CreatureLocomotion[] prologue;
        private float openingTime;
        private Vector3 openingCenter;
        internal bool ShowingOpening => prologue != null;
        internal string OpeningCaption => openingTime < 2.45f ? "OSSOR • THE BONE KING" : "DIG PARTS   •   BUILD YOUR ARMY";

        private void BeginOpening()
        {
            if (!exploration.Guided || exploration.GateOpened || exploration.Monsters.Count != 0 ||
                exploration.KnowsMapPoint("intro/ossor") || exploration.TestingGates ||
                exploration.DistinctPartCount > 0 || !exploration.CanReceiveParts) return;
            var boss = System.Array.Find(sector.encounters, e => e.id == "skeleton-king");
            if (boss == null) return;
            exploration.LearnMapPoint("intro/ossor");
            exploration.SaveArmy();
            player.SetInputSuppressed(true);
            exploration.SuspendForLaboratory(true);
            follow.enabled = false;
            overhead = (view.transform.position,view.transform.rotation,view.fieldOfView);
            openingCenter = player.transform.position + Vector3.forward * 3.6f;
            prologue = new CreatureLocomotion[4];
            for (int i=0;i<4;i++)
            {
                var offset = i == 0 ? Vector3.forward * 1.65f : new Vector3((i-2)*1.3f,0,-2.25f);
                var rig = CreatureArmy.CreateRig(sector.rigTemplate,sector.transform,openingCenter+offset,
                    Quaternion.identity,i == 0 ? boss.parts : sector.encounters[i].parts);
                var actor = prologue[i] = revival.CreateActor(rig);
                actor.creature.rotation = actor.Facing(-offset);
                if (i == 0)
                {
                    rig.transform.localScale *= 2.65f;
                    if (sector.crown != null && actor.head.Bone != null)
                    {
                        var crown = Instantiate(sector.crown,actor.head.Bone);
                        crown.transform.SetLocalPositionAndRotation(new Vector3(0,.20f,0),Quaternion.identity);
                    }
                }
            }
            combat.Play(sector.gateBurst,prologue[0].creature.position,sector.gateClip);
            exploration.Analytics?.Track("intro_start");
        }

        private bool PlayOpening(float dt)
        {
            if (!ShowingOpening) return false;
            float previous = openingTime;
            openingTime += dt;
            bool skip = openingTime > .25f && Pointer.current?.press.wasPressedThisFrame == true;
            if (openingTime >= 4.6f || skip)
            {
                exploration.Analytics?.Track("intro_end",("skip",skip?1:0));
                EndOpening();
                exploration.RevealFirstSite();
                return true;
            }
            var king = prologue[0];
            float t = openingTime;
            if (t < 1f) king.Rise(ArmySector.Arrival.Buried,t,false);
            else if (t < 2.75f) king.Attack(openingCenter,(t-1f)/1.75f,dt,false,true);
            else king.StandGuard(player.transform.position,dt,true);
            for (int i=1;i<4;i++)
            {
                var ally = prologue[i];
                float advance = Mathf.Clamp01((t-.12f*i)/1.2f)-Mathf.Clamp01((previous-.12f*i)/1.2f);
                if (advance > 0) ally.UpdateEscort(Vector3.forward*(advance*2.35f),1.2f,2.4f,dt);
                else if (t < 2.18f) ally.Attack(king.creature.position,Mathf.Repeat(t*1.6f+i*.21f,1f),dt);
                else ally.Collapse(Mathf.Clamp01((t-2.18f)*1.9f));
            }
            if (previous < 2.18f && t >= 2.18f)
                combat.Play(sector.hitBurst,openingCenter+Vector3.up*.62f,sector.hitClip);
            float blend = Mathf.SmoothStep(0,1,(t-3.55f)/1.05f);
            var eye = openingCenter + new Vector3(Mathf.Lerp(-1.6f,1.3f,t/4f),4.3f,-8.8f);
            Vector3 center = openingCenter + Vector3.up*1.28f;
            view.transform.SetPositionAndRotation(Vector3.Lerp(eye,overhead.Position,blend),
                Quaternion.Slerp(Quaternion.LookRotation(center-eye),overhead.Rotation,blend));
            view.fieldOfView = Mathf.Lerp(40f, overhead.Fov, blend);
            if (t >= 3.6f)
                foreach (var actor in prologue) actor.creature.gameObject.SetActive(false);
            return true;
        }

        private void EndOpening()
        {
            if (prologue == null) return;
            foreach (var actor in prologue)
            {
                actor.DestroyWalk();
                if (actor.creature != null) Destroy(actor.creature.gameObject);
            }
            prologue = null;
            if (view != null && follow != null && player != null && exploration != null) FinishBossReveal();
        }

        internal void CelebrateFind()
        {
            if (InCombat || !CanOpenWorldMap) return;
            bool audible = true;
            foreach (var member in army.Members)
            {
                if (member.Record.Defeated || member.Target != null) continue;
                member.Motion.BeginEscort(true);
                combat.Play(sector.soulBurst,member.Position+Vector3.up*.6f,audible ? sector.gateClip : null);
                audible = false;
            }
        }
    }
}
