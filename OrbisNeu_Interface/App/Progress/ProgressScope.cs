using System;
using SpacerUnion.Common;

namespace SpacerUnion
{
    /// <summary>
    /// The progress window for work that begins in the interface and goes on in the C++ part.
    /// The C++ part takes the open window over and closes it at its own end; closing it once more here does no harm.
    /// </summary>
    internal sealed class ProgressScope : IDisposable
    {
        public ProgressScope(string titleKey)
        {
            ProgressExports.Open(Localizator.Get(titleKey));
        }

        public void Dispose()
        {
            ProgressExports.Close();
        }
    }
}
