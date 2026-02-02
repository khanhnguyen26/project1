using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace CosmeticsStore.Models
{
    /// <summary>
    /// Compare attribute that normalizes strings before comparison (trim, normalize Unicode form, remove zero-width chars).
    /// </summary>
    public class NormalizedCompareAttribute : ValidationAttribute
    {
        private readonly string _otherProperty;

        public NormalizedCompareAttribute(string otherProperty)
        {
            _otherProperty = otherProperty;
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            // Get other property's value for comparison
            var property = validationContext.ObjectType.GetProperty(_otherProperty);
            if (property == null)
            {
                return new ValidationResult($"Unknown property: {_otherProperty}");
            }

            var otherValue = property.GetValue(validationContext.ObjectInstance);

            // Normalize both strings
            string normalizeForCompare(string s)
            {
                if (s == null) return string.Empty;
                try
                {
                    var normalized = s.Normalize(System.Text.NormalizationForm.FormC).Trim();
                    normalized = Regex.Replace(normalized, "[\u200B\u200C\u200D\uFEFF]", "");
                    return normalized;
                }
                catch
                {
                    return s?.Trim() ?? string.Empty;
                }
            }

            var thisNormalized = normalizeForCompare(value as string);
            var otherNormalized = normalizeForCompare(otherValue as string);

            if (!string.Equals(thisNormalized, otherNormalized, StringComparison.Ordinal))
            {
                return new ValidationResult(ErrorMessage);
            }

            return ValidationResult.Success;
        }
    }
}