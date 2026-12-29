namespace ShamanSurvivor.Runtime
{
    public static class RunTransitionUtility
    {
        public static bool IsActive(RunPhase phase) => phase == RunPhase.MainPhase || phase == RunPhase.FinalPhase;
        public static bool CanSimulate(in RunState run) => IsActive(run.Phase) && !run.Paused;

        public static void Finish(ref RunState run, RunPhase phase)
        {
            run.Phase = phase;
            run.Paused = false;
        }

        public static void Apply(ref RunState run, RunCommand command, bool choosingUpgrade)
        {
            if (!IsActive(run.Phase)) return;
            switch (command)
            {
                case RunCommand.Pause:
                    if (!choosingUpgrade) run.Paused = true;
                    break;
                case RunCommand.Resume: run.Paused = false; break;
                case RunCommand.Exit: Finish(ref run, RunPhase.Exited); break;
                case RunCommand.Victory:
                    if (run.Phase == RunPhase.FinalPhase) 
                        Finish(ref run, RunPhase.Victory);
                    break;
            }
        }
    }
}