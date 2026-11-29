/*
doas -su mylife.root
Package Manager errors.

A small exception tree so callers can catch exactly as much as they want:
PackageError for everything PM-related, or the concrete class below.

do you like exceptions in it? 😋
*/

namespace Perhaps.Pm;

public class PackageError : Exception
{
    // Base class for every package-manager error.
    public PackageError(string message) : base(message) { }
}

public class PackageNotFound : PackageError
{
    public PackageNotFound(string message) : base(message) { }
}

public class PackageAlreadyInstalled : PackageError
{
    public PackageAlreadyInstalled(string message) : base(message) { }
}

public class DependencyError : PackageError
{
    public DependencyError(string message) : base(message) { }
}

public class ConflictError : PackageError
{
    public ConflictError(string message) : base(message) { }
}

public class FileConflict : PackageError
{
    public FileConflict(string message) : base(message) { }
}

public class VersionError : PackageError
{
    public VersionError(string message) : base(message) { }
}

public class RepositoryError : PackageError
{
    public RepositoryError(string message) : base(message) { }
}

public class SourceError : PackageError
{
    public SourceError(string message) : base(message) { }
}

public class StoreError : PackageError
{
    public StoreError(string message) : base(message) { }
}

public class BackendError : PackageError
{
    public BackendError(string message) : base(message) { }
}

public class TransactionError : PackageError
{
    public TransactionError(string message) : base(message) { }
}

public class RollbackError : TransactionError
{
    public RollbackError(string message) : base(message) { }
}

public class HookError : TransactionError
{
    public HookError(string message) : base(message) { }
}

public class UnregisteredCommand : Exception
{
    /*
    Compatibility warning from the story MPM: declared command is absent.

    Real MPM registries contain story-only command names that are never
    implemented; this warning is informational and must not abort a query.
    Python raised it as a Warning.  Here it is still an exception, and
    CheckRegistry only throws it when strict is true.
    */
    public UnregisteredCommand(string message) : base(message) { }
}
