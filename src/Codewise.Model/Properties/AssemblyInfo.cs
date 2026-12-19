using System.Runtime.CompilerServices;

// The persistence adapter hydrates the aggregate from the technical model format. Hydration
// members stay internal so use cases cannot bypass aggregate invariants.
[assembly: InternalsVisibleTo("Codewise.Infrastructure")]
[assembly: InternalsVisibleTo("Codewise.Application.Tests")]
