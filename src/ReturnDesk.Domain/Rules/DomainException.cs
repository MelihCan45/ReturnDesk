namespace ReturnDesk.Domain.Rules;

// Bir iş kuralı ihlal edildiğinde fırlatılır
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
