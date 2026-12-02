using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace MediCare.Web.Infrastructure.Localization;

/// <summary>
/// Gives every validation attribute that has no ErrorMessage of its own an English template
/// ("The {0} field is required."). Data-annotations localization only translates attributes that have
/// an ErrorMessage, so without this the built-in messages would stay English in Arabic.
/// The templates are keys in SharedResource.ar.resx.
/// </summary>
public class DefaultValidationMessagesProvider : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            // Skip messages the team wrote themselves; replace only empty ones and the framework's built-in
            // English defaults ([EmailAddress] / [Phone] come with "The {0} field is not a valid …").
            var isBuiltInDefault = attribute.ErrorMessage?.StartsWith("The {0} field is not a valid", StringComparison.Ordinal) == true;
            if (attribute.ErrorMessageResourceType is not null || (!string.IsNullOrEmpty(attribute.ErrorMessage) && !isBuiltInDefault))
                continue;

            attribute.ErrorMessage = attribute switch
            {
                RequiredAttribute => "The {0} field is required.",
                StringLengthAttribute { MinimumLength: > 0 } => "The {0} must be between {2} and {1} characters.",
                StringLengthAttribute => "The {0} must be at most {1} characters.",
                MaxLengthAttribute => "The {0} must be at most {1} characters.",
                RangeAttribute => "The {0} must be between {1} and {2}.",
                EmailAddressAttribute => "Enter a valid email address.",
                PhoneAttribute => "Enter a valid phone number.",
                CompareAttribute => "{0} and {1} do not match.",
                _ => attribute.ErrorMessage
            };
        }
    }
}
