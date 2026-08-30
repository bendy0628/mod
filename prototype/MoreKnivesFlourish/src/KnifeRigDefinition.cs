namespace HowToFish.MoreKnives;

internal sealed class KnifeRigDefinition
{
	public KnifeModelRigDefinition Model { get; private set; }

	public GripPoseDefinition RuntimeGripPose { get; private set; }

	public GripPoseDefinition CompatibilityGripPose { get; private set; }

	public string InspectProfileId { get; private set; }

	public string HandPoseProfileId { get; private set; }

	public KnifeRigDefinition(KnifeModelRigDefinition model, GripPoseDefinition runtimeGripPose, GripPoseDefinition compatibilityGripPose, string inspectProfileId, string handPoseProfileId)
	{
		Model = model;
		RuntimeGripPose = runtimeGripPose;
		CompatibilityGripPose = compatibilityGripPose;
		InspectProfileId = inspectProfileId;
		HandPoseProfileId = handPoseProfileId;
	}
}
