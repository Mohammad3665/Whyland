using Whyland.Domain.Common.Errors;

using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;

namespace Whyland.Domain.Model.Catalog.Course.Errors;

/// <summary>Every failure the <see cref="CourseEntity"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class CourseErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<CourseEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<CourseEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The slug is not in the URL-safe lower-case kebab shape.</summary>
    /// <returns>The error for a malformed slug.</returns>
    public static DomainError InvalidSlug() =>
        DomainError.For<CourseEntity>(nameof(InvalidSlug), ErrorType.Validation, nameof(CourseEntity.Slug));

    /// <summary>A paid course must carry a price greater than zero.</summary>
    /// <returns>The error for a price the domain refuses.</returns>
    public static DomainError InvalidPrice() =>
        DomainError.For<CourseEntity>(nameof(InvalidPrice), ErrorType.Validation, nameof(CourseEntity.Price));

    /// <summary>The discount value does not fit its type or the price.</summary>
    /// <returns>The error for a discount the domain refuses.</returns>
    public static DomainError InvalidDiscount() =>
        DomainError.For<CourseEntity>(nameof(InvalidDiscount), ErrorType.Validation, nameof(CourseEntity.DiscountValue));

    /// <summary>A fixed-amount discount needs a paid course to subtract from.</summary>
    /// <returns>The error for a discount on a free product.</returns>
    public static DomainError DiscountRequiresPrice() =>
        DomainError.For<CourseEntity>(nameof(DiscountRequiresPrice), ErrorType.Validation, nameof(CourseEntity.DiscountValue));

    /// <summary>The display status is not one of the known values.</summary>
    /// <returns>The error for an unknown display status.</returns>
    public static DomainError InvalidDisplayStatus() =>
        DomainError.For<CourseEntity>(nameof(InvalidDisplayStatus), ErrorType.Validation, nameof(CourseEntity.DisplayStatus));

    /// <summary>No course exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(CourseId id) =>
        DomainError.For<CourseEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>No published course exists with the given slug.</summary>
    /// <param name="slug">The slug that was looked up.</param>
    /// <returns>The not-found error for the slug.</returns>
    public static DomainError NotFoundBySlug(string slug) =>
        DomainError.For<CourseEntity>(nameof(NotFoundBySlug), ErrorType.NotFound, field: null, ("Slug", slug));

    /// <summary>Another course already uses this slug.</summary>
    /// <param name="slug">The slug that is already taken.</param>
    /// <returns>The error for a slug another row already uses.</returns>
    public static DomainError SlugTaken(string slug) =>
        DomainError.For<CourseEntity>(nameof(SlugTaken), ErrorType.Validation, nameof(CourseEntity.Slug), ("Slug", slug));

    /// <summary>A category the form selected is missing, deleted or inactive.</summary>
    /// <param name="id">The identifier of the unavailable category.</param>
    /// <returns>The error for a category the course cannot use.</returns>
    public static DomainError CategoryUnavailable(CategoryId id) =>
        DomainError.For<CourseEntity>(nameof(CategoryUnavailable), ErrorType.Validation, field: null, ("Id", id));

    /// <summary>An instructor the form selected is missing or belongs to an inactive account.</summary>
    /// <param name="id">The identifier of the unavailable instructor profile.</param>
    /// <returns>The error for an instructor who cannot teach the course.</returns>
    public static DomainError InstructorUnavailable(InstructorProfileId id) =>
        DomainError.For<CourseEntity>(nameof(InstructorUnavailable), ErrorType.Validation, field: null, ("Id", id));

    /// <summary>A course must have at least one instructor.</summary>
    /// <returns>The error for a course with no instructor.</returns>
    public static DomainError InstructorRequired() =>
        DomainError.For<CourseEntity>(nameof(InstructorRequired), ErrorType.Validation, field: "InstructorIds");

    /// <summary>The course could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<CourseEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The course could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<CourseEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The course could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CourseEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The course could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<CourseEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>A live course already uses the slug this trashed row brings back.</summary>
    /// <param name="slug">The slug that clashed.</param>
    /// <returns>The error for a slug the restore cannot reuse.</returns>
    public static DomainError RestoreSlugTaken(string slug) =>
        DomainError.For<CourseEntity>(nameof(RestoreSlugTaken), ErrorType.Validation, nameof(CourseEntity.Slug), ("Slug", slug));

    /// <summary>The course could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<CourseEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The courses could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<CourseEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The requested course could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be read.</returns>
    public static DomainError DetailsFailed() =>
        DomainError.For<CourseEntity>(nameof(DetailsFailed), ErrorType.Unexpected);

    /// <summary>The category and instructor selectors could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the options could not be read.</returns>
    public static DomainError OptionsFailed() =>
        DomainError.For<CourseEntity>(nameof(OptionsFailed), ErrorType.Unexpected);

    /// <summary>The account has no wishlist link to that course, so there is nothing to remove. The wishlist is a link row rather than an aggregate of its own, so its failures are reported here.</summary>
    /// <param name="courseId">The course that was asked about.</param>
    /// <returns>The error for a course that is not on the wishlist.</returns>
    public static DomainError NotInWishlist(CourseId courseId) =>
        DomainError.For<CourseEntity>(
            nameof(NotInWishlist), ErrorType.NotFound, field: null, ("CourseId", courseId));

    /// <summary>The wishlist link could not be removed (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the course could not be removed from the wishlist.</returns>
    public static DomainError FavoriteRemoveFailed() =>
        DomainError.For<CourseEntity>(nameof(FavoriteRemoveFailed), ErrorType.Unexpected);

    /// <summary>The course is already on the account's wishlist.</summary>
    /// <param name="courseId">The course that was already saved.</param>
    /// <returns>The error for a course already on the wishlist.</returns>
    public static DomainError AlreadyInWishlist(CourseId courseId) =>
        DomainError.For<CourseEntity>(
            nameof(AlreadyInWishlist), ErrorType.Validation, field: null, ("CourseId", courseId));

    /// <summary>The wishlist link could not be added (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the course could not be added to the wishlist.</returns>
    public static DomainError FavoriteAddFailed() =>
        DomainError.For<CourseEntity>(nameof(FavoriteAddFailed), ErrorType.Unexpected);
}
