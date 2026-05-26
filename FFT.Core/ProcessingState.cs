namespace FFT.Core
{
    public enum ProcessingStage
    {
        Idle = 0,
        ForwardTransform = 1,
        PhaseScrambling = 2,
        InverseTransform = 3,
        Completed = 4
    }

    public readonly struct ProcessingState
    {
        public readonly ProcessingStage Stage;
        public readonly int PercentComplete;

        public ProcessingState(ProcessingStage stage, int percentComplete)
        {
            Stage = stage;
            PercentComplete = percentComplete;
        }
    }
}
