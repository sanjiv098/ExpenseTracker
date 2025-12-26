using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;

namespace ExpenseTracker.Filters
{
    public class GlobalExceptionFilters :FilterAttribute, IExceptionFilter
    {
        public void OnException(ExceptionContext filterContext)
        {
            if (filterContext.ExceptionHandled)
                return;

            var request = filterContext.HttpContext.Request;

            var formData = request.Form.AllKeys?
                .ToDictionary(k => k, k => request.Form[k]);

            var queryData = request.QueryString.AllKeys?
                .ToDictionary(k => k, k => request.QueryString[k]);

            Log.Error(filterContext.Exception,
                "Unhandled exception | {Controller}/{Action} | Form={@Form} | Query={@Query}",
                filterContext.RouteData.Values["controller"],
                filterContext.RouteData.Values["action"],
                formData,
                queryData
            );

            filterContext.ExceptionHandled = true;
            filterContext.HttpContext.Response.StatusCode = 500;
            filterContext.HttpContext.Response.TrySkipIisCustomErrors = true;

            if (request.IsAjaxRequest())
            {
                filterContext.Result = new JsonResult
                {
                    Data = new { success = false, message = "Unexpected error occurred" },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
            }
            else
            {
                filterContext.Result = new ViewResult
                {
                    ViewName = "~/Views/Shared/Error.cshtml"
                };
            }
        }


    }
}