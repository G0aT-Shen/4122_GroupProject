namespace Whisper.Prototype
{
    public static class PrototypeSessionRules
    {
        public static PrototypeState ResolveFinalState(PrototypeState current, PrototypeState requested)
        {
            return current == PrototypeState.Playing ? requested : current;
        }
    }
}
