using System;

namespace GhostPalsSort.Logic.Tutorial
{
    // Serialized by the tutorial config; public fields on purpose.
    [Serializable]
    public struct TutorialStep
    {
        public TutorialStepKind Kind;
        public int TubeIndex;
        public string Message;

        public TutorialStep(TutorialStepKind kind, int tubeIndex, string message)
        {
            Kind = kind;
            TubeIndex = tubeIndex;
            Message = message;
        }
    }
}
