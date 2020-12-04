using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Web;
using System.Web.Http.Filters;

namespace PaymentGateway.Controllers
{
    public class ExceptionHandlerFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            context.Response = context.Request.CreateResponse(System.Net.HttpStatusCode.InternalServerError, new Models.BaseResponse
            {
                IsSuccessful = false,
                ErrorMessage = context.Exception.Message
            });

        }
    }
}