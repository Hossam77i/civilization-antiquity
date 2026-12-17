namespace Game.Agronomy
{
    /// <summary>
    /// Polymorphic contract for domesticable or improvable biological organisms (plants and animals).
    /// </summary>
    public interface IAgronomySubject
    {
        uint SubjectId { get; }
        string Identifier { get; }
        string DisplayName { get; }
        float DroughtTolerance { get; }
        float DiseaseResistance { get; }
    }
}
