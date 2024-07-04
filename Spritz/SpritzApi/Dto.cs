using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SpritzApiClient
{
    public class CreateUserResponseDto
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string ApiKey { get; set; }
    }

    public class ValidateKeyResponseDto
    {
        public string ApiKey { get; set; }
        public string UserId { get; set; }
        public string Email { get; set; }
    }
}