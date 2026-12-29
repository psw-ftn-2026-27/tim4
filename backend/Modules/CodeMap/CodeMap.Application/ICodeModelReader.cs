using CodeMap.Domain;

namespace CodeMap.Application;

// Reads the model of the modules' code. Implemented in Infrastructure, because only it may
// know that the code is read from compiled files.
public interface ICodeModelReader
{
    CodeModel Read();
}
