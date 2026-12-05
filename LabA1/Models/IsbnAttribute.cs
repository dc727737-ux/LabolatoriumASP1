using System.ComponentModel.DataAnnotations;

namespace LabA1.Models;

public class IsbnAttribute : ValidationAttribute
{
    private readonly bool _requiredControlSum;

    public IsbnAttribute(bool requiredControlSum = true)
    {
        _requiredControlSum = requiredControlSum;

    }

    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            ErrorMessage = "Isbn nie może mieć wartości null";
            return false;
        }

        if (value is not string isbn)
        {
            ErrorMessage = "Isbn musi być podany jako łańcuch";
            return false;
        }

        var normalized = isbn.Replace("-", "").Replace(" ", "");

        if (normalized.Length != 10 && normalized.Length != 13)
        {
            ErrorMessage = "Isbn musi miec długosc 10 lub 13";
            return false;
        }

        if (normalized.Length == 13)
        {
            if (!normalized.All(char.IsDigit))
            {
                ErrorMessage = "ISBN-13 musi zawierać tylko cyfry";
                return false;
            }

            if (_requiredControlSum)
            {
                var sum = 0;
                for (var i = 0; i < 13; i++)
                {
                    sum += (normalized[i] - '0') * (i % 2 == 0 ? 1 : 3);
                }

                if (sum % 10 != 0)
                {
                    ErrorMessage = "Nieprawidłowa suma kontrolna ISBN";
                    return false;
                }
            }
        }
        else
        {
            if (!normalized[..9].All(char.IsDigit) ||
                !(char.IsDigit(normalized[^1]) || normalized[^1] == 'X'))
            {
                ErrorMessage = "ISBN-10 musi zawierać dziewięć cyfr i cyfrę kontrolną";
                return false;
            }
        }

        return true;
    }
}

    
    