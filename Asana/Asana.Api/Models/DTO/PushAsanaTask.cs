using Asana.Api.Interfaces;
using System;
using System.Collections.Generic;

namespace Asana.Api.Models.DTO
{
    public class PushAsanaTask
    {
        public string approval_status { get; set; } // Conditional Reflects the approval status of this task. This field is kept in sync with completed, meaning pending translates to false while approved, rejected, and changes_requested translate to true. If you set completed to true, this field will be set to approved.
        public string assignee { get; set; } // Gid of a user.
        public string assignee_section { get; set; } // The assignee section is a subdivision of a project that groups tasks together in the assignee's "My Tasks" list. It can either be a header above a list of tasks in a list view or a column in a board view of "My Tasks."
        public string assignee_status { get; set; } // Deprecated Scheduling status of this task for the user it is assigned to. This field can only be set if the assignee is non-null. Setting this field to "inbox" or "upcoming" inserts it at the top of the section, while the other options will insert at the bottom.
        public bool completed { get; set; } // True if the task is currently marked complete, false if not.
        public Completed_By completed_by { get; set; } // A user object represents an account in Asana that can be given access to various workspaces, projects, and tasks.
        public Dictionary<string, string> custom_fields { get; set; } // An object where each key is a Custom Field gid and each value is an enum gid, string, or number.
        public DateTime? due_at { get; set; } // The UTC date and time on which this task is due, or null if the task has no due time. This takes an ISO 8601 date string in UTC and should not be used together with due_on.
        public string due_on { get; set; } // The localized date on which this task is due, or null if the task has no due date. This takes a date with YYYY-MM-DD format and should not be used together with due_at.
        public External external { get; set; } // OAuth Required. Conditional. This field is returned only if external values are set or included by using Opt In.
        public string[] followers { get; set; } // Create-Only An array of strings identifying users. These can either be the string "me", an email, or the gid of a user. In order to change followers on an existing task use addFollowers and removeFollowers.
        public string html_notes { get; set; } // Opt In. The notes of the text with formatting as HTML.
        public bool liked { get; set; } // True if the task is liked by the authorized user, false if not.
        public string name { get; set; } // Name of the task. This is generally a short sentence fragment that fits on a line in the UI for maximum readability. However, it can be longer.
        public string notes { get; set; } // Free-form textual information associated with the task (i.e. its description).
        public string parent { get; set; } // Gid of a task.
        public string[] projects { get; set; } // Create-Only Array of project gids. In order to change projects on an existing task use addProject and removeProject.
        public string resource_subtype { get; set; } // The subtype of this resource. Different subtypes retain many of the same fields and behavior, but may render differently in Asana or represent resources with different semantic meaning.
        public DateTime? start_at { get; set; } // Date and time on which work begins for the task, or null if the task has no start time. This takes an ISO 8601 date string in UTC and should not be used together with start_on.
        public string start_on { get; set; } // The day on which work begins for the task , or null if the task has no start date. This takes a date with YYYY-MM-DD format and should not be used together with start_at.
        public string[] tags { get; set; } // Create-Only Array of tag gids. In order to change tags on an existing task use addTag and removeTag.
        public string workspace { get; set; } // Gid of a workspace.
    }

    public class Completed_By
    {
        public string name { get; set; }
    }

    public class External
    {
        public string data { get; set; }
        public string gid { get; set; }
    }

}
