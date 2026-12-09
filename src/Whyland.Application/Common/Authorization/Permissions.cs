namespace Whyland.Application.Common.Authorization;

/// <summary>Contains all system permission keys used throughout the application for authorization.</summary>
public static class Permissions
{
    /// <summary>Course management permissions.</summary>
    public static class Courses
    {
        /// <summary>Permission to view courses.</summary>
        public const string View = "course.view";
        /// <summary>Permission to create courses.</summary>
        public const string Create = "course.create";
        /// <summary>Permission to edit existing courses.</summary>
        public const string Edit = "course.edit";
        /// <summary>Permission to delete courses.</summary>
        public const string Delete = "course.delete";
    }

    /// <summary>Category management permissions.</summary>
    public static class Categories
    {
        /// <summary>Permission to view categories.</summary>
        public const string View = "category.view";
        /// <summary>Permission to create categories.</summary>
        public const string Create = "category.create";
        /// <summary>Permission to edit existing categories.</summary>
        public const string Edit = "category.edit";
        /// <summary>Permission to delete categories.</summary>
        public const string Delete = "category.delete";
    }

    /// <summary>User management permissions.</summary>
    public static class Users
    {
        /// <summary>Permission to view users.</summary>
        public const string View = "user.view";
        /// <summary>Permission to create users.</summary>
        public const string Create = "user.create";
        /// <summary>Permission to edit existing users.</summary>
        public const string Edit = "user.edit";
        /// <summary>Permission to delete users.</summary>
        public const string Delete = "user.delete";
    }

    /// <summary>Role management permissions.</summary>
    public static class Roles
    {
        /// <summary>Permission to view roles.</summary>
        public const string View = "role.view";
        /// <summary>Permission to create roles.</summary>
        public const string Create = "role.create";
        /// <summary>Permission to edit existing roles.</summary>
        public const string Edit = "role.edit";
        /// <summary>Permission to delete roles.</summary>
        public const string Delete = "role.delete";
    }

    /// <summary>Permission management permissions.</summary>
    public static class PermissionManagement
    {
        /// <summary>Permission to view assigned permissions.</summary>
        public const string View = "permission.view";
        /// <summary>Permission to grant new permissions.</summary>
        public const string Create = "permission.create";
        /// <summary>Permission to change existing permissions.</summary>
        public const string Edit = "permission.edit";
        /// <summary>Permission to revoke permissions.</summary>
        public const string Delete = "permission.delete";
    }

    /// <summary>Order permissions.</summary>
    public static class Orders
    {
        /// <summary>Permission to view orders.</summary>
        public const string View = "order.view";
    }

    /// <summary>Payment permissions.</summary>
    public static class Payments
    {
        /// <summary>Permission to view payments.</summary>
        public const string View = "payment.view";
    }

    /// <summary>Invoice permissions. An issued invoice is immutable, so the panel only reads it: browse, filter, inspect and download the PDF, never rewrite a snapshot.</summary>
    public static class Invoices
    {
        /// <summary>Permission to view invoices.</summary>
        public const string View = "invoice.view";
    }

    /// <summary>Coupon management permissions.</summary>
    public static class Coupons
    {
        /// <summary>Permission to view coupons.</summary>
        public const string View = "coupon.view";
        /// <summary>Permission to create coupons.</summary>
        public const string Create = "coupon.create";
        /// <summary>Permission to edit existing coupons.</summary>
        public const string Edit = "coupon.edit";
        /// <summary>Permission to delete coupons.</summary>
        public const string Delete = "coupon.delete";
    }

    /// <summary>Blog management permissions.</summary>
    public static class Blogs
    {
        /// <summary>Permission to view blog posts.</summary>
        public const string View = "blog.view";
        /// <summary>Permission to create blog posts.</summary>
        public const string Create = "blog.create";
        /// <summary>Permission to edit existing blog posts.</summary>
        public const string Edit = "blog.edit";
        /// <summary>Permission to delete blog posts.</summary>
        public const string Delete = "blog.delete";
    }

    /// <summary>Blog category permissions (Blog/BlogCategories).</summary>
    public static class BlogCategories
    {
        /// <summary>Permission to view blog categories.</summary>
        public const string View = "blogcategory.view";
        /// <summary>Permission to create blog categories.</summary>
        public const string Create = "blogcategory.create";
        /// <summary>Permission to edit existing blog categories.</summary>
        public const string Edit = "blogcategory.edit";
        /// <summary>Permission to delete blog categories.</summary>
        public const string Delete = "blogcategory.delete";
    }

    /// <summary>Site FAQ permissions (Content/Faqs). Deliberately separate from the course FAQ module, which manages the questions attached to one course and keeps its own keys.</summary>
    public static class Faqs
    {
        /// <summary>Permission to view site FAQs.</summary>
        public const string View = "faq.view";
        /// <summary>Permission to create site FAQs.</summary>
        public const string Create = "faq.create";
        /// <summary>Permission to edit existing site FAQs.</summary>
        public const string Edit = "faq.edit";
        /// <summary>Permission to delete site FAQs.</summary>
        public const string Delete = "faq.delete";
    }

    /// <summary>Comment moderation permissions on per-course and per-article admin pages. Comments are written by customers on the public site, so the panel only reads and removes them.</summary>
    public static class Comments
    {
        /// <summary>Permission to view comments.</summary>
        public const string View = "comment.view";
        /// <summary>Permission to delete comments.</summary>
        public const string Delete = "comment.delete";
    }

    /// <summary>System settings permissions.</summary>
    public static class Settings
    {
        /// <summary>Permission to view system settings.</summary>
        public const string View = "setting.view";
        /// <summary>Permission to edit system settings.</summary>
        public const string Edit = "setting.edit";
    }

    /// <summary>Support ticketing and department/topic management permissions.</summary>
    public static class Tickets
    {
        /// <summary>Permission to view the support ticket inbox, thread details, and protected support attachments.</summary>
        public const string View = "ticket.view";
        /// <summary>Permission to reply to tickets, close tickets, override priority, and transfer tickets across departments/topics.</summary>
        public const string Reply = "ticket.reply";
        /// <summary>Permission to soft-delete, restore, and permanently purge tickets.</summary>
        public const string Delete = "ticket.delete";
        /// <summary>Permission to create, edit, delete, restore, and purge support departments and their topics.</summary>
        public const string DepartmentManage = "ticket.department.manage";
    }

    /// <summary>Dashboard access permissions.</summary>
    public static class Dashboard
    {
        /// <summary>Permission to view the admin dashboard.</summary>
        public const string View = "dashboard.view";
    }
}
