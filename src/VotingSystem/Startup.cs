using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VotingSystem.Authorization;
using VotingSystem.Data;
using VotingSystem.Services;

namespace VotingSystem
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(
                    Configuration.GetConnectionString("DefaultConnection")));
            services.AddDatabaseDeveloperPageExceptionFilter();
            services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.AddTransient<IEmailSender, EmailSender>();
            services.Configure<EmailSenderOptions>(Configuration.GetSection(EmailSenderOptions.EmailSender));

            services.AddScoped<VoteService>();
            services.AddScoped<IAuthorizationHandler, IsVoteOwnerHandler>();

            services.AddControllersWithViews();
            services.AddRazorPages();

            // if (env)
            // {
            //     services.AddWebOptimizer(minifyJavaScript:false,minifyCss:false);
            // }
            // else
            // {
            //     services.AddWebOptimizer();
            // }

            string[] bundleCssFiles = {
                "wwwroot/lib/bootstrap/dist/css/bootstrap.css",
                "wwwroot/lib/font-awesome/css/all.css",
                "wwwroot/lib/jquery-datetimepicker/jquery.datetimepicker.css",
                "wwwroot/css/site.css"
            };

            string[] minifyJsFiles = {
                "wwwroot/lib/jquery/jquery.js",
                "wwwroot/lib/jquery-datetimepicker/jquery.datetimepicker.full.js",
                "wwwroot/lib/bootstrap/dist/js/bootstrap.js",
                "wwwroot/lib/clipboard/dist/clipboard.js",
                "wwwroot/js/site.js"
            };
            services.AddWebOptimizer(pipeline =>
            {
                pipeline.AddCssBundle("/css/all.css", bundleCssFiles)
                    .UseContentRoot();

                pipeline.AddCssBundle("/css/bootstrap.css", "wwwroot/lib/bootstrap/dist/css/bootstrap.css")
                    .UseContentRoot();
                pipeline.AddCssBundle("/css/font-awesome.css", "wwwroot/lib/font-awesome/css/all.css")
                    .UseContentRoot();
                pipeline.AddCssBundle("/css/jquery.datetimepicker.css", "wwwroot/lib/jquery-datetimepicker/jquery.datetimepicker.css")
                    .UseContentRoot();
                pipeline.MinifyCssFiles("/css/site.css");

                pipeline.AddJavaScriptBundle("/js/vendor.js", minifyJsFiles)
                    .UseContentRoot();

                pipeline.MinifyJsFiles("/js/site.js");
            });

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            });

            services.AddAuthentication().AddMicrosoftAccount(microsoftOptions =>
            {
                microsoftOptions.ClientId = Configuration["Authentication:Microsoft:ClientId"];
                microsoftOptions.ClientSecret = Configuration["Authentication:Microsoft:ClientSecret"];
            });

            services.AddAuthorization(options =>
            {
                options.AddPolicy(
                    "CanManageVote",
                    policyBuilder => policyBuilder
                        .AddRequirements(new IsVoteOwnerRequirement()));
            });
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILogger<Startup> logger)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseForwardedHeaders();
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseForwardedHeaders();
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                //app.UseHsts();
            }

            app.UseWebOptimizer();

            //app.UseHttpsRedirection();
            app.Use((context, next) =>
            {

                context.Request.Scheme = "https";

                context.Request.IsHttps = true;

                return next();

            });
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
                endpoints.MapRazorPages();
            });
        }
    }
}
