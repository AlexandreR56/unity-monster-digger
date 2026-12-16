using TMPro;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    // Let the player and formation pass underneath without disappearing behind the banner.
    public sealed class EntrancePlaque : MonoBehaviour
    {
        public SpriteRenderer board, portrait;
        public TextMeshPro caption;
        private GravediggerExploration exploration;
        private float opacity = 1;

        internal void Bind(GravediggerExploration owner) => exploration = owner;

        private void LateUpdate()
        {
            if (exploration == null) return;
            Vector3 offset = exploration.PlayerPosition-transform.position;
            float target = Mathf.Abs(offset.x) < 3f && offset.z > .1f && offset.z < 7 ? .08f : 1f;
            if (target == opacity) return;
            opacity = Mathf.MoveTowards(opacity,target,Time.deltaTime*6);
            var tint = new Color(1,1,1,opacity);
            board.color = portrait.color = tint;
            caption.alpha = opacity;
        }
    }
}
