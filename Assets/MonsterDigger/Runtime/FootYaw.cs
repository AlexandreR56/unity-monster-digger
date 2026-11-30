using UnityEngine;

namespace MonsterDigger
{
    public static class FootYaw
    {
        public static Quaternion SoleFrame(Transform root, Transform foot, float restYaw) =>
            foot == null ? Quaternion.identity : Quaternion.Inverse(foot.rotation) *
                root.rotation * Quaternion.AngleAxis(restYaw, Vector3.up);

        public static Quaternion SoleFrame(Transform root, Transform foot, Transform toe)
        {
            Vector3 direction = foot != null && toe != null
                ? root.InverseTransformDirection(toe.position - foot.position)
                : Vector3.forward;
            return SoleFrame(root, foot, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
        }

        public static float Measure(Transform root, Transform foot, Quaternion soleFrame)
        {
            Quaternion orientation = Quaternion.Inverse(root.rotation) * foot.rotation * soleFrame;
            // Swing and twist separate toe-out from heel lift.
            if (orientation.y * orientation.y + orientation.w * orientation.w < .0001f)
                return 0f;
            return Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(orientation.y, orientation.w) * Mathf.Rad2Deg);
        }

        public static void Limit(Transform root, Transform foot, Quaternion soleFrame, float maximumYaw, float weight)
        {
            if (foot == null || weight <= 0f)
                return;
            float yaw = Measure(root, foot, soleFrame);
            float correction = Mathf.Clamp(yaw, -maximumYaw, maximumYaw) - yaw;
            foot.rotation = Quaternion.AngleAxis(correction * weight, root.up) * foot.rotation;
        }
    }
}
