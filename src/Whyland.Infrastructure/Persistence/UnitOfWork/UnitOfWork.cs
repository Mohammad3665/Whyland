using Microsoft.EntityFrameworkCore.Storage;
using Whyland.Domain.Model.Blog.BlogCategory.Repositories;
using Whyland.Domain.Model.Blog.BlogPost.Repositories;
using Whyland.Domain.Model.Catalog.Course.Repositories;
using Whyland.Domain.Model.Catalog.Episode.Repositories;
using Whyland.Domain.Model.Catalog.EpisodeAttachment.Repositories;
using Whyland.Domain.Model.Commerce.Cart.Repositories;
using Whyland.Domain.Model.Commerce.Checkout.Repositories;
using Whyland.Domain.Model.Commerce.Coupon.Repositories;
using Whyland.Domain.Model.Commerce.Invoice.Repositories;
using Whyland.Domain.Model.Commerce.Order.Repositories;
using Whyland.Domain.Model.Commerce.Payment.Repositories;
using Whyland.Domain.Model.Learning.UserCourse.Repositories;
using Whyland.Domain.Model.Learning.UserEpisodeProgress.Repositories;
using Whyland.Domain.Model.Interactions.Comment.Repositories;
using Whyland.Domain.Model.Interactions.FavoriteCourse.Repositories;
using Whyland.Domain.Model.Content.Faq.Repositories;
using Whyland.Domain.Model.Content.Search.Repositories;
using Whyland.Domain.Model.Dashboard.Repositories;
using Whyland.Domain.Model.Settings.SiteSetting.Repositories;
using Whyland.Infrastructure.Persistence.Repositories.Blog.BlogCategory;
using Whyland.Infrastructure.Persistence.Repositories.Blog.BlogPost;
using Whyland.Infrastructure.Persistence.Repositories.Catalog.Category;
using Whyland.Infrastructure.Persistence.Repositories.Catalog.Course;
using Whyland.Infrastructure.Persistence.Repositories.Catalog.CourseFaq;
using Whyland.Infrastructure.Persistence.Repositories.Catalog.CourseSection;
using Whyland.Infrastructure.Persistence.Repositories.Catalog.Episode;
using Whyland.Infrastructure.Persistence.Repositories.Catalog.EpisodeAttachment;
using Whyland.Infrastructure.Persistence.Repositories.Commerce.Cart;
using Whyland.Infrastructure.Persistence.Repositories.Commerce.Checkout;
using Whyland.Infrastructure.Persistence.Repositories.Commerce.Coupon;
using Whyland.Infrastructure.Persistence.Repositories.Commerce.Invoice;
using Whyland.Infrastructure.Persistence.Repositories.Commerce.Order;
using Whyland.Infrastructure.Persistence.Repositories.Commerce.Payment;
using Whyland.Infrastructure.Persistence.Repositories.Dashboard;
using Whyland.Infrastructure.Persistence.Repositories.Learning.UserCourse;
using Whyland.Infrastructure.Persistence.Repositories.Learning.UserEpisodeProgress;
using Whyland.Infrastructure.Persistence.Repositories.Content;
using Whyland.Infrastructure.Persistence.Repositories.Content.Faq;
using Whyland.Infrastructure.Persistence.Repositories.Identity.ExternalLogin;
using Whyland.Infrastructure.Persistence.Repositories.Identity.InstructorProfile;
using Whyland.Infrastructure.Persistence.Repositories.Identity.OtpRequest;
using Whyland.Infrastructure.Persistence.Repositories.Identity.Roles;
using Whyland.Infrastructure.Persistence.Repositories.Identity.User;
using Whyland.Infrastructure.Persistence.Repositories.Interactions.Comment;
using Whyland.Infrastructure.Persistence.Repositories.Interactions.FavoriteCourse;
using Whyland.Infrastructure.Persistence.Repositories.Settings.SiteSetting;
using Whyland.Infrastructure.Persistence.Repositories.Support.Ticket;
using Whyland.Infrastructure.Persistence.Repositories.Support.TicketDepartment;
using Whyland.Infrastructure.Persistence.Repositories.Support.TicketTopic;

namespace Whyland.Infrastructure.Persistence.UnitOfWork;

/// <summary>The EF Core implementation of <see cref="IUnitOfWork"/>. Coordinates change persistence and database transactions around a single <see cref="WhylandDbContext"/>.</summary>
public class UnitOfWork(WhylandDbContext context, NpgsqlDataSource dataSource) : IUnitOfWork
{
    #region Repositories

    private IFaqCommandRepository? _faqCommandRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IFaqCommandRepository"/>.</summary>
    public IFaqCommandRepository FaqCommandRepository => _faqCommandRepository ??= new FaqCommandRepository(context);

    private IFaqQueryRepository? _faqQueryRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IFaqQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public IFaqQueryRepository FaqQueryRepository => _faqQueryRepository ??= new FaqQueryRepository(dataSource);

    private ICategoryCommandRepository? _categoryCommandRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="ICategoryCommandRepository"/>.</summary>
    public ICategoryCommandRepository CategoryCommandRepository =>
        _categoryCommandRepository ??= new CategoryCommandRepository(context);

    private ICategoryQueryRepository? _categoryQueryRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="ICategoryQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public ICategoryQueryRepository CategoryQueryRepository =>
        _categoryQueryRepository ??= new CategoryQueryRepository(dataSource);

    private IBlogCategoryCommandRepository? _blogCategoryCommandRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IBlogCategoryCommandRepository"/>.</summary>
    public IBlogCategoryCommandRepository BlogCategoryCommandRepository =>
        _blogCategoryCommandRepository ??= new BlogCategoryCommandRepository(context);

    private IBlogCategoryQueryRepository? _blogCategoryQueryRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IBlogCategoryQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public IBlogCategoryQueryRepository BlogCategoryQueryRepository =>
        _blogCategoryQueryRepository ??= new BlogCategoryQueryRepository(dataSource);

    private IBlogPostCommandRepository? _blogPostCommandRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IBlogPostCommandRepository"/>.</summary>
    public IBlogPostCommandRepository BlogPostCommandRepository =>
        _blogPostCommandRepository ??= new BlogPostCommandRepository(context);

    private IBlogPostQueryRepository? _blogPostQueryRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IBlogPostQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public IBlogPostQueryRepository BlogPostQueryRepository =>
        _blogPostQueryRepository ??= new BlogPostQueryRepository(dataSource);

    private IPublicBlogQueryRepository? _publicBlogQueryRepository;
    /// <summary>Lazily creates the Dapper read repository behind the public blog listing and post page.</summary>
    public IPublicBlogQueryRepository PublicBlogQueryRepository =>
        _publicBlogQueryRepository ??= new PublicBlogQueryRepository(dataSource);

    private ICourseCommandRepository? _courseCommandRepository;

    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="ICourseCommandRepository"/>.</summary>
    public ICourseCommandRepository CourseCommandRepository =>
        _courseCommandRepository ??= new CourseCommandRepository(context);

    private ICourseQueryRepository? _courseQueryRepository;

    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="ICourseQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public ICourseQueryRepository CourseQueryRepository =>
        _courseQueryRepository ??= new CourseQueryRepository(dataSource);

    private ICourseSectionCommandRepository? _courseSectionCommandRepository;

    /// <summary>Lazily creates the command repository for a course's sections.</summary>
    public ICourseSectionCommandRepository CourseSectionCommandRepository =>
        _courseSectionCommandRepository ??= new CourseSectionCommandRepository(context);

    private ICourseSectionQueryRepository? _courseSectionQueryRepository;

    /// <summary>Lazily creates the Dapper read repository for a course's sections.</summary>
    public ICourseSectionQueryRepository CourseSectionQueryRepository =>
        _courseSectionQueryRepository ??= new CourseSectionQueryRepository(dataSource);

    private ICourseFaqCommandRepository? _courseFaqCommandRepository;

    /// <summary>Lazily creates the command repository for a course's FAQs.</summary>
    public ICourseFaqCommandRepository CourseFaqCommandRepository =>
        _courseFaqCommandRepository ??= new CourseFaqCommandRepository(context);

    private ICourseFaqQueryRepository? _courseFaqQueryRepository;

    /// <summary>Lazily creates the Dapper read repository for a course's FAQs.</summary>
    public ICourseFaqQueryRepository CourseFaqQueryRepository =>
        _courseFaqQueryRepository ??= new CourseFaqQueryRepository(dataSource);

    private IEpisodeCommandRepository? _episodeCommandRepository;

    /// <summary>Lazily creates the command repository for a section's episodes.</summary>
    public IEpisodeCommandRepository EpisodeCommandRepository =>
        _episodeCommandRepository ??= new EpisodeCommandRepository(context);

    private IEpisodeQueryRepository? _episodeQueryRepository;

    /// <summary>Lazily creates the Dapper read repository for a section's episodes.</summary>
    public IEpisodeQueryRepository EpisodeQueryRepository =>
        _episodeQueryRepository ??= new EpisodeQueryRepository(dataSource);

    private IEpisodeAttachmentCommandRepository? _episodeAttachmentCommandRepository;

    /// <summary>Lazily creates the command repository for an episode's attachments.</summary>
    public IEpisodeAttachmentCommandRepository EpisodeAttachmentCommandRepository =>
        _episodeAttachmentCommandRepository ??= new EpisodeAttachmentCommandRepository(context);

    private IEpisodeAttachmentQueryRepository? _episodeAttachmentQueryRepository;

    /// <summary>Lazily creates the Dapper read repository for an episode's attachments.</summary>
    public IEpisodeAttachmentQueryRepository EpisodeAttachmentQueryRepository =>
        _episodeAttachmentQueryRepository ??= new EpisodeAttachmentQueryRepository(dataSource);

    private IRoleCommandRepository? _roleCommandRepository;

    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IRoleCommandRepository"/>.</summary>
    public IRoleCommandRepository RoleCommandRepository =>
        _roleCommandRepository ??= new RoleCommandRepository(context);

    private IRoleQueryRepository? _roleQueryRepository;

    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IRoleQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public IRoleQueryRepository RoleQueryRepository =>
        _roleQueryRepository ??= new RoleQueryRepository(dataSource);

    private IOtpRequestCommandRepository? _otpRequestCommandRepository;

    /// <summary>Lazily-initialized repository for write (command) operations on OTP request entities. The instance is created on first access and cached for the lifetime of the unit of work.</summary>
    public IOtpRequestCommandRepository OtpRequestCommandRepository =>
        _otpRequestCommandRepository ??= new OtpRequestCommandRepository(context);

    private IUserCommandRepository? _userCommandRepository;

    /// <summary>Lazily-initialized repository for write (command) operations on User entities. The instance is created on first access and cached for the lifetime of the unit of work.</summary>
    public IUserCommandRepository UserCommandRepository =>
        _userCommandRepository ??= new UserCommandRepository(context);

    private IUserQueryRepository? _userQueryRepository;

    /// <summary>Lazily-initialized repository for read (query) operations on User entities.</summary>
    public IUserQueryRepository UserQueryRepository =>
        _userQueryRepository ??= new UserQueryRepository(dataSource);

    private IInstructorProfileCommandRepository? _instructorProfileCommandRepository;

    /// <summary>Lazily-initialized repository for write (command) operations on instructor profiles.</summary>
    public IInstructorProfileCommandRepository InstructorProfileCommandRepository =>
        _instructorProfileCommandRepository ??= new InstructorProfileCommandRepository(context);

    private IInstructorProfileQueryRepository? _instructorProfileQueryRepository;

    /// <summary>Lazily-initialized repository for read (query) operations on instructor profiles.</summary>
    public IInstructorProfileQueryRepository InstructorProfileQueryRepository =>
        _instructorProfileQueryRepository ??= new InstructorProfileQueryRepository(dataSource);

    private IProfileQueryRepository? _profileQueryRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IProfileQueryRepository"/>, built on the pooled Npgsql data source for Dapper queries.</summary>
    public IProfileQueryRepository ProfileQueryRepository =>
        _profileQueryRepository ??= new ProfileQueryRepository(dataSource);

    private IFavoriteCourseCommandRepository? _favoriteCourseCommandRepository;
    /// <summary>Lazily creates the singleton-per-unit-of-work <see cref="IFavoriteCourseCommandRepository"/>.</summary>
    public IFavoriteCourseCommandRepository FavoriteCourseCommandRepository =>
        _favoriteCourseCommandRepository ??= new FavoriteCourseCommandRepository(context);

    private ICommentCommandRepository? _commentCommandRepository;

    /// <summary>Lazily creates the command repository for comments.</summary>
    public ICommentCommandRepository CommentCommandRepository =>
        _commentCommandRepository ??= new CommentCommandRepository(context);

    private ICommentQueryRepository? _commentQueryRepository;

    /// <summary>Lazily creates the Dapper read repository for comments.</summary>
    public ICommentQueryRepository CommentQueryRepository =>
        _commentQueryRepository ??= new CommentQueryRepository(dataSource);

    private ICartQueryRepository? _cartQueryRepository;

    /// <summary>Lazily creates the Dapper read repository that resolves the catalog rows behind a cart.</summary>
    public ICartQueryRepository CartQueryRepository =>
        _cartQueryRepository ??= new CartQueryRepository(dataSource);

    private IPublicCourseQueryRepository? _publicCourseQueryRepository;

    /// <summary>Lazily creates the Dapper read repository behind the public course listing and course page.</summary>
    public IPublicCourseQueryRepository PublicCourseQueryRepository =>
        _publicCourseQueryRepository ??= new PublicCourseQueryRepository(dataSource);

    private IOrderCommandRepository? _orderCommandRepository;

    /// <summary>Lazily creates the command repository for orders and their lines.</summary>
    public IOrderCommandRepository OrderCommandRepository =>
        _orderCommandRepository ??= new OrderCommandRepository(context);

    private IPaymentCommandRepository? _paymentCommandRepository;

    /// <summary>Lazily creates the command repository for payment attempts.</summary>
    public IPaymentCommandRepository PaymentCommandRepository =>
        _paymentCommandRepository ??= new PaymentCommandRepository(context);

    private IInvoiceCommandRepository? _invoiceCommandRepository;

    /// <summary>Lazily creates the command repository for issued invoices.</summary>
    public IInvoiceCommandRepository InvoiceCommandRepository =>
        _invoiceCommandRepository ??= new InvoiceCommandRepository(context);

    private ICouponCommandRepository? _couponCommandRepository;

    /// <summary>Lazily creates the coupon repository, including its atomic usage reservation.</summary>
    public ICouponCommandRepository CouponCommandRepository =>
        _couponCommandRepository ??= new CouponCommandRepository(context);

    private IUserCourseCommandRepository? _userCourseCommandRepository;

    /// <summary>Lazily creates the command repository for the enrollment records.</summary>
    public IUserCourseCommandRepository UserCourseCommandRepository =>
        _userCourseCommandRepository ??= new UserCourseCommandRepository(context);

    private IUserEpisodeProgressCommandRepository? _userEpisodeProgressCommandRepository;

    /// <summary>Lazily creates the command repository for the playback progress.</summary>
    public IUserEpisodeProgressCommandRepository UserEpisodeProgressCommandRepository =>
        _userEpisodeProgressCommandRepository ??= new UserEpisodeProgressCommandRepository(context);

    private ICheckoutQueryRepository? _checkoutQueryRepository;

    /// <summary>Lazily creates the Dapper read repository behind the checkout pages.</summary>
    public ICheckoutQueryRepository CheckoutQueryRepository =>
        _checkoutQueryRepository ??= new CheckoutQueryRepository(dataSource);

    private ICouponQueryRepository? _couponQueryRepository;

    /// <summary>Lazily creates the Dapper read repository behind the admin coupon list.</summary>
    public ICouponQueryRepository CouponQueryRepository =>
        _couponQueryRepository ??= new CouponQueryRepository(dataSource);

    private IOrderQueryRepository? _orderQueryRepository;

    /// <summary>Lazily creates the Dapper read repository behind the admin order pages.</summary>
    public IOrderQueryRepository OrderQueryRepository =>
        _orderQueryRepository ??= new OrderQueryRepository(dataSource);

    private IPaymentQueryRepository? _paymentQueryRepository;

    /// <summary>Lazily creates the Dapper read repository behind the admin payment list.</summary>
    public IPaymentQueryRepository PaymentQueryRepository =>
        _paymentQueryRepository ??= new PaymentQueryRepository(dataSource);

    private IInvoiceQueryRepository? _invoiceQueryRepository;

    /// <summary>Lazily creates the Dapper read repository behind the admin invoice page.</summary>
    public IInvoiceQueryRepository InvoiceQueryRepository =>
        _invoiceQueryRepository ??= new InvoiceQueryRepository(dataSource);

    private IExternalLoginCommandRepository? _externalLoginCommandRepository;

    /// <summary>Lazily-initialized repository for external provider links.</summary>
    public IExternalLoginCommandRepository ExternalLoginCommandRepository =>
        _externalLoginCommandRepository ??= new ExternalLoginCommandRepository(context);

    private ISiteSettingCommandRepository? _siteSettingCommandRepository;

    /// <summary>Lazily-initialized EF Core repository for <c>SiteSetting</c> writes.</summary>
    public ISiteSettingCommandRepository SiteSettingCommandRepository =>
        _siteSettingCommandRepository ??= new SiteSettingCommandRepository(context);

    private ISiteSettingQueryRepository? _siteSettingQueryRepository;

    /// <summary>Lazily-initialized Dapper repository for <c>SiteSetting</c> reads and public footer categories.</summary>
    public ISiteSettingQueryRepository SiteSettingQueryRepository =>
        _siteSettingQueryRepository ??= new SiteSettingQueryRepository(dataSource);

    private IAdminDashboardQueryRepository? _adminDashboardQueryRepository;

    /// <summary>Lazily-initialized Dapper repository aggregating overview stats, monthly revenue, and recent items for the admin dashboard.</summary>
    public IAdminDashboardQueryRepository AdminDashboardQueryRepository =>
        _adminDashboardQueryRepository ??= new AdminDashboardQueryRepository(dataSource);

    private IAdminSearchQueryRepository? _adminSearchQueryRepository;

    /// <summary>Lazily-initialized Dapper repository executing permission-filtered global search across admin panel modules.</summary>
    public IAdminSearchQueryRepository AdminSearchQueryRepository =>
        _adminSearchQueryRepository ??= new AdminSearchQueryRepository(dataSource);

    /// <summary>Cached per-unit-of-work instance of <see cref="PublicSearchQueryRepository"/>.</summary>
    private IPublicSearchQueryRepository? _publicSearchQueryRepository;

    /// <summary>Lazily-initialized Dapper repository supplying live autocomplete suggestions over published courses and blog posts.</summary>
    public IPublicSearchQueryRepository PublicSearchQueryRepository =>
        _publicSearchQueryRepository ??= new PublicSearchQueryRepository(dataSource);

    /// <summary>Cached per-unit-of-work instance of <see cref="SalesReportQueryRepository"/>.</summary>
    private ISalesReportQueryRepository? _salesReportQueryRepository;

    /// <summary>Lazily-initialized Dapper repository aggregating sales KPIs, Jalali timelines, course rankings, coupon impact, and payment splits.</summary>
    public ISalesReportQueryRepository SalesReportQueryRepository =>
        _salesReportQueryRepository ??= new SalesReportQueryRepository(dataSource);

    private ITicketDepartmentCommandRepository? _ticketDepartmentCommandRepository;

    /// <summary>Lazily-initialized EF Core repository for support department writes.</summary>
    public ITicketDepartmentCommandRepository TicketDepartmentCommandRepository =>
        _ticketDepartmentCommandRepository ??= new TicketDepartmentCommandRepository(context);

    private ITicketDepartmentQueryRepository? _ticketDepartmentQueryRepository;

    /// <summary>Lazily-initialized Dapper repository for support department reads.</summary>
    public ITicketDepartmentQueryRepository TicketDepartmentQueryRepository =>
        _ticketDepartmentQueryRepository ??= new TicketDepartmentQueryRepository(dataSource);

    private ITicketTopicCommandRepository? _ticketTopicCommandRepository;

    /// <summary>Lazily-initialized EF Core repository for support topic writes.</summary>
    public ITicketTopicCommandRepository TicketTopicCommandRepository =>
        _ticketTopicCommandRepository ??= new TicketTopicCommandRepository(context);

    private ITicketTopicQueryRepository? _ticketTopicQueryRepository;

    /// <summary>Lazily-initialized Dapper repository for support topic reads.</summary>
    public ITicketTopicQueryRepository TicketTopicQueryRepository =>
        _ticketTopicQueryRepository ??= new TicketTopicQueryRepository(dataSource);

    private ITicketCommandRepository? _ticketCommandRepository;

    /// <summary>Lazily-initialized EF Core repository for support ticket aggregate writes.</summary>
    public ITicketCommandRepository TicketCommandRepository =>
        _ticketCommandRepository ??= new TicketCommandRepository(context);

    private ITicketQueryRepository? _ticketQueryRepository;

    /// <summary>Lazily-initialized Dapper repository for support ticket reads and unread counters.</summary>
    public ITicketQueryRepository TicketQueryRepository =>
        _ticketQueryRepository ??= new TicketQueryRepository(dataSource);
    #endregion


    #region Save

    /// <summary>Persists all tracked changes to the database.</summary>
    /// <param name="cancellationToken">A token to cancel the save operation.</param>
    /// <returns><see cref="Result.Success"/> when the save completed, or the failure result.</returns>
    public async Task<Result> SaveAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    #endregion

    #region Transaction

    Task<Result> IUnitOfWork.SaveAsync(CancellationToken cancellationToken)
    {
        return SaveAsync(cancellationToken);
    }
    IExecutionStrategy IUnitOfWork.CreateExecutionStrategy()
    {
        return context.Database.CreateExecutionStrategy();
    }

    Task<IDbContextTransaction> IUnitOfWork.BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return BeginTransactionAsync(cancellationToken);
    }

    Task IUnitOfWork.CommitTransactionAsync(IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        return CommitTransactionAsync(transaction, cancellationToken);
    }

    Task IUnitOfWork.RollbackTransactionAsync(IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        return RollbackTransactionAsync(transaction, cancellationToken);
    }

    /// <summary>Begins a database transaction for grouping multiple persistence operations.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The started database transaction.</returns>
    public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return await context.Database.BeginTransactionAsync(cancellationToken);
    }

    /// <summary>Commits the given transaction, making its changes permanent.</summary>
    /// <param name="transaction">The transaction to commit; must not be <c>null</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    public async Task CommitTransactionAsync(IDbContextTransaction? transaction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Rolls back the given transaction, discarding all of its changes.</summary>
    /// <param name="transaction">The transaction to roll back; must not be <c>null</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    public async Task RollbackTransactionAsync(IDbContextTransaction? transaction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        await transaction.RollbackAsync(cancellationToken);

    }

    #endregion

    #region Dispose

    /// <summary>Disposes the underlying scoped <see cref="WhylandDbContext"/>.</summary>
    public async ValueTask DisposeAsync()
    {
        await context.DisposeAsync();
    }

    #endregion
}
