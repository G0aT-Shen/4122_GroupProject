namespace Whisper.Core
{
    public static class BossSanGate
    {
        public const int RequiredSan = 40;

        public static bool CanEnter(int currentSan)
        {
            return currentSan >= RequiredSan;
        }

        public static bool CanEnter(SanState san)
        {
            return san != null && CanEnter(san.Current);
        }
    }
}
