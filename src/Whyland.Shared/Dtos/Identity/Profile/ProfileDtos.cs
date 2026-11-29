namespace Whyland.Shared.Dtos.Identity.Profile;

/// <summary>
/// The signed-in account as the profile dashboard shows it: identity, contact data, avatar, the
/// optional personal fields and the counts the dashboard asks for.
/// </summary>
/// <param name="Id">The account identifier.</param>
/// <param name="FirstName">Given name as stored.</param>
/// <param name="LastName">Family name as stored.</param>
/// <param name="Email">E-mail address, or null when the account has none.</param>
/// <param name="PhoneNumber">The sign-in number, or null when the account has none.</param>
/// <param name="Avatar">Avatar path/URL from the profile; null means the page shows the fallback icon.</param>
/// <param name="BirthDate">Optional date of birth.</param>
/// <param name="Gender">Optional gender as its stored numeric value.</param>
/// <param name="CreatedAt">UTC time the account was opened («عضو وایلند از»).</param>
/// <param name="HasPassword">True when a local password exists, so the password page knows what to ask for.</param>
/// <param name="CourseCount">How many courses the account owns.</param>
/// <param name="FavoriteCount">How many courses the account marked as a favorite.</param>
/// <param name="OrderCount">How many orders the account placed.</param>
/// <param name="RoleTitles">Titles of the roles assigned to the account, as one cell; null when none is assigned.</param>
public sealed record ProfileAccountDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    string? Avatar,
    DateOnly? BirthDate,
    int? Gender,
    DateTime CreatedAt,
    bool HasPassword,
    long CourseCount,
    long FavoriteCount,
    long OrderCount,
    string? RoleTitles);

/// <summary>One purchased course as the «دوره‌های خریداری شده» list renders it.</summary>
/// <param name="CourseId">Identifier of the course.</param>
/// <param name="Name">Course title.</param>
/// <param name="Slug">Public slug, used for the link to the course page.</param>
/// <param name="ImageUrl">Main image URL, or null when the course has no image.</param>
/// <param name="InstructorName">Instructors as one cell, or null when none is assigned.</param>
/// <param name="CategoryName">Categories as one cell, or null when none is assigned.</param>
/// <param name="PurchasedAt">UTC time the course was bought.</param>
/// <param name="EpisodeCount">How many published episodes the course has.</param>
/// <param name="CompletedEpisodes">How many of them this account has finished.</param>
/// <param name="LastEpisodeId">The episode the account watched last, so «ادامه یادگیری» resumes there; null when it never started.</param>
public sealed record ProfileCourseItemDto(
    long CourseId,
    string Name,
    string Slug,
    string? ImageUrl,
    string? InstructorName,
    string? CategoryName,
    DateTime PurchasedAt,
    int EpisodeCount,
    int CompletedEpisodes,
    long? LastEpisodeId);

/// <summary>One favorited course as the «دوره‌های مورد علاقه» list renders it.</summary>
/// <param name="CourseId">Identifier of the course.</param>
/// <param name="Name">Course title.</param>
/// <param name="Slug">Public slug, used for the link to the course page.</param>
/// <param name="ImageUrl">Main image URL, or null when the course has no image.</param>
/// <param name="InstructorName">Instructors as one cell, or null when none is assigned.</param>
/// <param name="CategoryName">Categories as one cell, or null when none is assigned.</param>
/// <param name="Price">List price, or null for a free course.</param>
/// <param name="FinalPrice">Price after the active discount, or null for a free course.</param>
public sealed record ProfileFavoriteItemDto(
    long CourseId,
    string Name,
    string Slug,
    string? ImageUrl,
    string? InstructorName,
    string? CategoryName,
    decimal? Price,
    decimal? FinalPrice);

/// <summary>One payment as the «تاریخچه پرداخت‌ها» table renders it.</summary>
/// <param name="Id">Identifier of the payment.</param>
/// <param name="OrderId">The order the payment belongs to.</param>
/// <param name="InvoiceNumber">Number of the invoice issued for that order, when one exists.</param>
/// <param name="Amount">Amount that was charged.</param>
/// <param name="PaymentMethod">Stored numeric value of the gateway.</param>
/// <param name="Status">Stored numeric value of the payment state.</param>
/// <param name="TrackingNumber">Reference the gateway returned, when it returned one.</param>
/// <param name="PaidAt">UTC time the gateway confirmed the payment.</param>
/// <param name="CreatedAt">UTC time the payment row was created.</param>
/// <param name="InvoiceId">Identifier of the invoice issued for the order, so the row can open it.</param>
public sealed record ProfilePaymentItemDto(
    Guid Id,
    Guid OrderId,
    string? InvoiceNumber,
    decimal Amount,
    int PaymentMethod,
    int Status,
    string? TrackingNumber,
    DateTime? PaidAt,
    DateTime CreatedAt,
    Guid? InvoiceId);

/// <summary>One invoice as the «فاکتورها» list renders it.</summary>
/// <param name="Id">Identifier of the invoice.</param>
/// <param name="InvoiceNumber">Human-facing invoice number.</param>
/// <param name="InvoiceDate">UTC time the invoice was issued.</param>
/// <param name="FinalAmount">Amount payable on the invoice.</param>
/// <param name="PaymentStatus">Stored numeric value of the payment state.</param>
public sealed record ProfileInvoiceItemDto(
    Guid Id,
    string InvoiceNumber,
    DateTime InvoiceDate,
    decimal FinalAmount,
    int PaymentStatus);

/// <summary>One invoice with the customer data and the lines it was issued for.</summary>
/// <param name="Id">Identifier of the invoice.</param>
/// <param name="InvoiceNumber">Human-facing invoice number.</param>
/// <param name="InvoiceDate">UTC time the invoice was issued.</param>
/// <param name="OrderId">The order the invoice belongs to.</param>
/// <param name="PaymentMethod">Stored numeric value of the gateway, when the invoice has a payment.</param>
/// <param name="TrackingNumber">Reference the gateway returned, when it returned one.</param>
/// <param name="CustomerName">Name the invoice was issued to.</param>
/// <param name="CustomerPhone">Phone the invoice was issued to.</param>
/// <param name="CustomerEmail">E-mail the invoice was issued to.</param>
/// <param name="Subtotal">Sum of the lines before every discount.</param>
/// <param name="Discount">Line discount total.</param>
/// <param name="CouponCode">Coupon that was applied, when one was.</param>
/// <param name="CouponDiscount">Amount the coupon took off.</param>
/// <param name="Tax">Tax added to the total.</param>
/// <param name="FinalAmount">Amount payable on the invoice.</param>
/// <param name="PaymentStatus">Stored numeric value of the payment state.</param>
/// <param name="Items">The lines the invoice was issued for.</param>
public sealed record ProfileInvoiceDetailsDto(
    Guid Id,
    string InvoiceNumber,
    DateTime InvoiceDate,
    Guid OrderId,
    int? PaymentMethod,
    string? TrackingNumber,
    string? CustomerName,
    string? CustomerPhone,
    string? CustomerEmail,
    decimal Subtotal,
    decimal Discount,
    string? CouponCode,
    decimal CouponDiscount,
    decimal Tax,
    decimal FinalAmount,
    int PaymentStatus,
    IReadOnlyList<ProfileInvoiceLineDto> Items);

/// <summary>One line of an invoice.</summary>
/// <param name="ProductName">Course name the line was issued for.</param>
/// <param name="Quantity">Number of seats bought on this line.</param>
/// <param name="UnitPrice">Price of one seat.</param>
/// <param name="Discount">Discount applied to this line.</param>
/// <param name="TotalPrice">Line total after its discount.</param>
public sealed record ProfileInvoiceLineDto(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal TotalPrice);
