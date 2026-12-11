using System.Runtime.CompilerServices;

// Hyphration needs to finish legacy data's backwards compatibility on demand, which isn't
// something to offer as public API
[assembly: InternalsVisibleTo("AtMycelia.Hyphlow.Editor")]
[assembly: InternalsVisibleTo("HyphlowEditorTests")]
