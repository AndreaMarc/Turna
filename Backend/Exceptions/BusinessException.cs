namespace Turna.Backend.Exceptions;

/// <summary>
/// Eccezione per errori di business logic
/// </summary>
public class BusinessException : Exception
{
    public BusinessException(string message) : base(message)
    {
    }

    public BusinessException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Eccezione per risorse non trovate
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} con ID {key} non trovato")
    {
    }
}

/// <summary>
/// Eccezione per operazioni non autorizzate
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }

    public UnauthorizedException()
        : base("Non sei autorizzato a eseguire questa operazione")
    {
    }
}

/// <summary>
/// Eccezione per conflitti (es. email duplicata)
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

/// <summary>
/// Eccezione per richieste non valide (Bad Request)
/// </summary>
public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message)
    {
    }
}
