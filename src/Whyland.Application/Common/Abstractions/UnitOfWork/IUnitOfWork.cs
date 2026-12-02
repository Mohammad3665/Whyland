using Microsoft.EntityFrameworkCore.Storage;
using Whyland.Domain.Model.Authorization.Role.Repositories;
using Whyland.Domain.Model.Blog.BlogCategory.Repositories;
using Whyland.Domain.Model.Blog.BlogPost.Repositories;
using Whyland.Domain.Model.Catalog.Category.Repositories;
using Whyland.Domain.Model.Catalog.Course.Repositories;
using Whyland.Domain.Model.Catalog.CourseFaq.Repositories;
using Whyland.Domain.Model.Catalog.CourseSection.Repositories;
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
using Whyland.Domain.Model.Identity.ExternalLogin.Repositories;
using Whyland.Domain.Model.Identity.InstructorProfile.Repositories;
using Whyland.Domain.Model.Identity.OtpRequest.Repositories;
using Whyland.Domain.Model.Identity.User.Repositories;
using Whyland.Domain.Model.Interactions.Comment.Repositories;
using Whyland.Domain.Model.Interactions.FavoriteCourse.Repositories;
using Whyland.Domain.Model.Content.Faq.Repositories;
using Whyland.Domain.Model.Content.Search.Repositories;
using Whyland.Domain.Model.Dashboard.Repositories;
using Whyland.Domain.Model.Settings.SiteSetting.Repositories;

namespace Whyland.Application.Common.Abstractions.UnitOfWork;

/// <summary>
/// Unit of Work pattern for coordinating multiple repositories and database transactions.
/// </summary>
/// <remarks>
/// Provides a unified interface for all repositories and ensures transactional consistency.
/// All changes are committed together or rolled back entirely.
/// </remarks>
public interface IUnitOfWork : IAsyncDisposable
{
    #region Repositories

    /// <summary>
    /// Repository for write (command) operations on FAQ entities.
    /// </summary>
    IFaqCommandRepository FaqCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on FAQ entities.
    /// </summary>
    IFaqQueryRepository FaqQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on Category entities.
    /// </summary>
    ICategoryCommandRepository CategoryCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on Category entities.
    /// </summary>
    ICategoryQueryRepository CategoryQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on blog category entities.
    /// </summary>
    IBlogCategoryCommandRepository BlogCategoryCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on blog category entities.
    /// </summary>
    IBlogCategoryQueryRepository BlogCategoryQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on blog post entities.
    /// </summary>
    IBlogPostCommandRepository BlogPostCommandRepository { get; }

    /// <summary>
    /// Repository behind the public blog (s13.1.5): published posts only, with their categories and
    /// the posts written around one article.
    /// </summary>
    IPublicBlogQueryRepository PublicBlogQueryRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on blog post entities.
    /// </summary>
    IBlogPostQueryRepository BlogPostQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on Course entities.
    /// </summary>
    ICourseCommandRepository CourseCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on Course entities.
    /// </summary>
    ICourseQueryRepository CourseQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on course sections.
    /// </summary>
    ICourseSectionCommandRepository CourseSectionCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on course sections.
    /// </summary>
    ICourseSectionQueryRepository CourseSectionQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on course FAQs.
    /// </summary>
    ICourseFaqCommandRepository CourseFaqCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on course FAQs.
    /// </summary>
    ICourseFaqQueryRepository CourseFaqQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on episode entities.
    /// </summary>
    IEpisodeCommandRepository EpisodeCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on episode entities.
    /// </summary>
    IEpisodeQueryRepository EpisodeQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on episode attachments.
    /// </summary>
    IEpisodeAttachmentCommandRepository EpisodeAttachmentCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on episode attachments.
    /// </summary>
    IEpisodeAttachmentQueryRepository EpisodeAttachmentQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on Role entities.
    /// </summary>
    IRoleCommandRepository RoleCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on Role entities.
    /// </summary>
    IRoleQueryRepository RoleQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on OTP request entities.
    /// </summary>
    IOtpRequestCommandRepository OtpRequestCommandRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on User entities.
    /// </summary>
    IUserCommandRepository UserCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on User entities.
    /// </summary>
    IUserQueryRepository UserQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on instructor profiles.
    /// </summary>
    IInstructorProfileCommandRepository InstructorProfileCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on instructor profiles.
    /// </summary>
    IInstructorProfileQueryRepository InstructorProfileQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on external provider links (s5.4).
    /// </summary>
    IExternalLoginCommandRepository ExternalLoginCommandRepository { get; }

    /// <summary>
    /// Repository for the signed-in account's own pages: the dashboard, the edit form and the lists
    /// under it.
    /// </summary>
    IProfileQueryRepository ProfileQueryRepository { get; }

    /// <summary>
    /// Repository for write operations on the favorite (wishlist) link between an account and a course.
    /// </summary>
    IFavoriteCourseCommandRepository FavoriteCourseCommandRepository { get; }

    /// <summary>
    /// Repository for write operations on comments left on a course or a blog post.
    /// </summary>
    ICommentCommandRepository CommentCommandRepository { get; }

    /// <summary>
    /// Repository for read operations on comments: the course thread, the admin table and one row.
    /// </summary>
    ICommentQueryRepository CommentQueryRepository { get; }

    /// <summary>
    /// Repository for the catalog rows behind the cart and the ownership check (s9.2, s9.3).
    /// </summary>
    ICartQueryRepository CartQueryRepository { get; }

    /// <summary>
    /// Repository behind the public course listing and course page (s7.2, s13.2): published rows
    /// only, resolved against a whitelist of public filter columns.
    /// </summary>
    IPublicCourseQueryRepository PublicCourseQueryRepository { get; }

    /// <summary>
    /// Repository for write operations on orders and their lines (s9.5).
    /// </summary>
    IOrderCommandRepository OrderCommandRepository { get; }

    /// <summary>
    /// Repository for write operations on payment attempts (s9.9).
    /// </summary>
    IPaymentCommandRepository PaymentCommandRepository { get; }

    /// <summary>
    /// Repository for issuing invoices; an issued invoice is never updated (s10).
    /// </summary>
    IInvoiceCommandRepository InvoiceCommandRepository { get; }

    /// <summary>
    /// Repository for coupons, including their atomic usage reservation (s9.4.12).
    /// </summary>
    ICouponCommandRepository CouponCommandRepository { get; }

    /// <summary>
    /// Repository for the enrollment records that grant course access (s9.1).
    /// </summary>
    IUserCourseCommandRepository UserCourseCommandRepository { get; }

    /// <summary>
    /// Repository for the per-user playback progress that «ادامه یادگیری» resumes from (s4.7).
    /// </summary>
    IUserEpisodeProgressCommandRepository UserEpisodeProgressCommandRepository { get; }

    /// <summary>
    /// Read side of the checkout pages: the customer snapshot and the order summary (s13.4).
    /// </summary>
    ICheckoutQueryRepository CheckoutQueryRepository { get; }

    /// <summary>
    /// Read side of the admin coupon list, including its derived status (s9.4.14).
    /// </summary>
    ICouponQueryRepository CouponQueryRepository { get; }

    /// <summary>
    /// Read side of the admin order pages: the paged list and one order's details (s7.1, s7.2).
    /// </summary>
    IOrderQueryRepository OrderQueryRepository { get; }

    /// <summary>
    /// Read side of the admin payment list (s8.1).
    /// </summary>
    IPaymentQueryRepository PaymentQueryRepository { get; }

    /// <summary>
    /// Read side of the admin invoice page: the paged list and one invoice's snapshot (s8.3, s8.4).
    /// </summary>
    IInvoiceQueryRepository InvoiceQueryRepository { get; }

    /// <summary>
    /// Repository for write (command) operations on <c>SiteSetting</c> entries.
    /// </summary>
    ISiteSettingCommandRepository SiteSettingCommandRepository { get; }

    /// <summary>
    /// Repository for read (query) operations on <c>SiteSetting</c> and public layout navigation.
    /// </summary>
    ISiteSettingQueryRepository SiteSettingQueryRepository { get; }

    /// <summary>
    /// Read-side repository powering the admin dashboard overview metrics, charts, and recent activity.
    /// </summary>
    IAdminDashboardQueryRepository AdminDashboardQueryRepository { get; }

    /// <summary>
    /// Read-side repository powering the permission-scoped global header search in the admin panel.
    /// </summary>
    IAdminSearchQueryRepository AdminSearchQueryRepository { get; }

    /// <summary>
    /// Read-side repository supplying live public autocomplete suggestions over published courses and blog articles.
    /// </summary>
    IPublicSearchQueryRepository PublicSearchQueryRepository { get; }

    /// <summary>
    /// Read-side repository supplying date-filtered financial, course, coupon, and payment analytics for the admin sales report.
    /// </summary>
    ISalesReportQueryRepository SalesReportQueryRepository { get; }

    #endregion

    #region Transactions

    /// <summary>
    /// Saves all changes without a transaction.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success result or failure with error details.</returns>
    Task<Result> SaveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the execution strategy the context is configured with.
    /// </summary>
    /// <remarks>
    /// A configured retrying strategy (for example <c>EnableRetryOnFailure</c>) refuses a user-initiated
    /// transaction that was not started through it, so the caller must run the whole
    /// begin/execute/commit sequence as one retriable unit returned by this method.
    /// </remarks>
    /// <returns>The execution strategy of the underlying persistence provider.</returns>
    IExecutionStrategy CreateExecutionStrategy();

    /// <summary>
    /// Begins a new database transaction.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The started transaction, to be finished with <see cref="CommitTransactionAsync"/> or <see cref="RollbackTransactionAsync"/>.</returns>
    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Commits the transaction, persisting every change made inside it.
    /// </summary>
    /// <param name="transaction">The transaction to commit.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous commit operation.</returns>
    Task CommitTransactionAsync(
        IDbContextTransaction transaction,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Rolls the transaction back, discarding every change made inside it.
    /// </summary>
    /// <param name="transaction">The transaction to roll back.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous rollback operation.</returns>
    Task RollbackTransactionAsync(
        IDbContextTransaction transaction,
        CancellationToken cancellationToken = default
    );
    #endregion
}
