namespace MuscuTrack.Models
{
    // States of the circuit screen (state machine):
    // Exercise --done/skip--> Rest (next exercise) | RoundRest (next round) | Finished
    // Rest, RoundRest --rest over or skipped--> Exercise
    public enum CircuitPhase { Exercise, Rest, RoundRest, Finished }
}
