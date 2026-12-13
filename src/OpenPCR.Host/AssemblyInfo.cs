using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("OpenPCR.Growth.Tests")]
[assembly: InternalsVisibleTo("OpenPCR.Host.Tests")]
// Server response conversion reuses the v2 wire mapping until v2 is retired; Host never references it.
[assembly: InternalsVisibleTo("OpenPCR.ServerImport")]
