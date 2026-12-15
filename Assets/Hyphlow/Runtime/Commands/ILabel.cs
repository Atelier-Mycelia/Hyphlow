namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// A Command that marks a spot in its Block for Jump and Call to go to, whether it's a
    /// legacy MonoBehaviour or a Hyphommand.
    /// </summary>
    public interface ILabel : ICommand, IHasKey
    {
    }
}
