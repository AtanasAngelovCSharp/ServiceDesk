using Microsoft.AspNetCore.Identity;

namespace ServiceDesk.Infrastructure.Identity;

public class BulgarianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError()
        => Error(nameof(DefaultError), "Възникна неочаквана грешка.");

    public override IdentityError ConcurrencyFailure()
        => Error(nameof(ConcurrencyFailure), "Данните бяха променени от друг потребител. Опитайте отново.");

    public override IdentityError PasswordMismatch()
        => Error(nameof(PasswordMismatch), "Грешна парола.");

    public override IdentityError InvalidToken()
        => Error(nameof(InvalidToken), "Невалиден код за потвърждение.");

    public override IdentityError InvalidUserName(string? userName)
        => Error(nameof(InvalidUserName), $"Потребителското име „{userName}“ е невалидно.");

    public override IdentityError InvalidEmail(string? email)
        => Error(nameof(InvalidEmail), $"Имейлът „{email}“ е невалиден.");

    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), $"Вече има профил с имейл „{userName}“.");

    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), $"Вече има профил с имейл „{email}“.");

    public override IdentityError InvalidRoleName(string? role)
        => Error(nameof(InvalidRoleName), $"Името на ролята „{role}“ е невалидно.");

    public override IdentityError DuplicateRoleName(string role)
        => Error(nameof(DuplicateRoleName), $"Ролята „{role}“ вече съществува.");

    public override IdentityError UserAlreadyInRole(string role)
        => Error(nameof(UserAlreadyInRole), $"Потребителят вече е в ролята „{role}“.");

    public override IdentityError UserNotInRole(string role)
        => Error(nameof(UserNotInRole), $"Потребителят не е в ролята „{role}“.");

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), $"Паролата трябва да е поне {length} символа.");

    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), "Паролата трябва да съдържа поне една цифра.");

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), "Паролата трябва да съдържа поне една малка латинска буква.");

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), "Паролата трябва да съдържа поне една главна латинска буква.");

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Error(nameof(PasswordRequiresNonAlphanumeric), "Паролата трябва да съдържа поне един специален символ.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        => Error(nameof(PasswordRequiresUniqueChars), $"Паролата трябва да съдържа поне {uniqueChars} различни символа.");

    private static IdentityError Error(string code, string description)
        => new() { Code = code, Description = description };
}