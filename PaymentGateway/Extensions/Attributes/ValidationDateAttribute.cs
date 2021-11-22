using System;
using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Extensions.Attributes
{
    public class ValidationDateAttribute : ValidationAttribute
    {
        public override bool IsValid(object value)
        {
            DateTime dt = Convert.ToDateTime(value);
            return dt >= DateTime.Today;
        }
    }
}