using Gateway.WebApi.Constants;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.WebApi.Extensions.ReverseProxy.Service.User.Routes;

internal static class UserRouteExtensions
{
    internal static List<RouteConfig> ConfigureUserRoutes(this List<RouteConfig> routes)
    {
        routes.AddRange(
        [
            new RouteConfig
            {
                RouteId = "user-create-bidder",
                ClusterId = "user-cluster",
                Match = new RouteMatch
                {
                    Path = "/api/users/auth/register/bidder",
                    Methods = ["POST"]
                },
                Transforms = [
                    new Dictionary<string, string> {
                        { "PathPattern", "auth/register/bidder"}
                    }
                ]
            },
            new RouteConfig
            {
                RouteId = "user-create-seller",
                ClusterId = "user-cluster",
                Match = new RouteMatch
                {
                    Path = "/api/users/auth/register/seller",
                    Methods = ["POST"]
                },
                Transforms = [
                    new Dictionary<string, string> {
                        { "PathPattern", "auth/register/seller"}
                    }
                ]
            },
            new RouteConfig {
                RouteId = "user-login",
                ClusterId = "user-cluster",
                Match = new RouteMatch
                {
                    Path = "/api/users/auth/login",
                    Methods = ["POST"]
                },
                Transforms = [
                    new Dictionary<string, string> {
                        { "PathPattern", "auth/login"}
                    }
                ]
            },
            new RouteConfig
            {
                RouteId = "user-profile",
                ClusterId = "user-cluster",
                Match = new RouteMatch
                {
                    Path = "/api/users/profile/{**catch-all}",
                    Methods = ["GET", "PATCH"]
                },
                AuthorizationPolicy = AuthorizationConstants.Policies.RequireLoggedInUserCheck,
                Transforms = [
                    new Dictionary<string, string> {
                        { "PathPattern", "profile/{**catch-all}"}
                    }
                ]
            },
            new RouteConfig
            {
                RouteId = "user-account-bidder-activate",
                ClusterId = "user-cluster",
                Match = new RouteMatch
                {
                    Path = "/api/users/account/bidder/activate",
                    Methods = ["PATCH"]
                },
                AuthorizationPolicy = AuthorizationConstants.Policies.RequireLoggedInUserCheck,
                Transforms = [
                    new Dictionary<string, string> {
                        { "PathPattern", "account/bidder/activate"}
                    }
                ]
            },
            new RouteConfig
            {
                RouteId = "user-account-seller-review",
                ClusterId = "user-cluster",
                Match = new RouteMatch
                {
                    Path = "/api/users/account/seller/review",
                    Methods = ["PATCH"]
                },
                AuthorizationPolicy = AuthorizationConstants.Policies.RequireAdminRoleCheck,
                Transforms = [
                    new Dictionary<string, string> {
                        { "PathPattern", "account/seller/review"}
                    }
                ]
            },
        ]);

        return routes;
    }
}
