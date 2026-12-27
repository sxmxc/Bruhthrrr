using RootMotion.FinalIK;
using Avatar = ScheduleOne.AvatarFramework.Avatar;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class Handlebars
{
    private readonly Transform leftArm, leftElbow, leftHand, rightArm, rightElbow, rightHand;

    internal Handlebars(Avatar avatar)
    {
        var bones = avatar.Animation._ikController.BodyIK.references;
        leftArm = bones.leftUpperArm;
        leftElbow = bones.leftForearm;
        leftHand = bones.leftHand;
        rightArm = bones.rightUpperArm;
        rightElbow = bones.rightForearm;
        rightHand = bones.rightHand;
        if (!leftArm || !leftElbow || !leftHand || !rightArm || !rightElbow || !rightHand)
            throw new InvalidOperationException("Missing rider arm bones. Using the seated animation.");
    }

    internal void Align(Transform pivot, Transform seat)
    {
        // V1 grip centers in steering pivot space, including the mesh's local offset.
        var left = pivot.TransformPoint(new Vector3(-.435f, .62f, .03f));
        var right = pivot.TransformPoint(new Vector3(.435f, .62f, .03f));
        var down = -seat.up;
        var outward = seat.right * .35f;
        Reach(leftArm, leftElbow, leftHand, left, down - outward);
        Reach(rightArm, rightElbow, rightHand, right, down + outward);
    }

    // Solve only the arms after animation. Leave the player's full-body IK state alone.
    private static void Reach(Transform arm, Transform elbow, Transform hand, Vector3 grip, Vector3 bend)
    {
        var reach = grip - arm.position;
        var wrist = grip - reach.normalized * .065f;
        IKSolverTrigonometric.Solve(arm, elbow, hand, wrist, Vector3.Cross(bend, reach), 1f);
        hand.rotation = Quaternion.FromToRotation(hand.up, grip - hand.position) * hand.rotation;
    }
}
