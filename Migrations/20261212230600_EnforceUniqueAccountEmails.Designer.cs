using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnet_movie_api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261212230600_EnforceUniqueAccountEmails")]
    partial class EnforceUniqueAccountEmails
    {
    }
}
