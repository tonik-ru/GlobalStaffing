#region using

using Asana.Api.Models.DTO;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;

#endregion


namespace Asana.Api
{
    public class AsanaApiClient
    {
        private const string BaseUrl = "https://app.asana.com/api/1.0";
        private readonly string _token;

        public AsanaApiClient(string token)
        {
            _token = token;
        }


        #region Sync


        #region Users

        /// <summary>
        /// Get information about our own account
        /// </summary>
        /// <returns></returns>
        public AsanaResponse<AsanaUser> GetMe()
        {
            return GetMeAsync().GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the user records for all users in all workspaces and organizations accessible to the authenticated user.
        /// Accepts an optional workspace ID parameter.
        /// Results are sorted by user ID.
        /// </summary>
        /// <param name="workspace">The workspace or organization ID to filter users on.</param>
        /// <param name="team">The team ID to filter users on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetUsers(string workspace = "", string team = "", int limit = 0, string offset = "")
        {
            return GetUsersAsync(workspace, team, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the full user record for the single user with the provided ID.
        /// </summary>
        /// <param name="gid">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaUser> GetUser(string gid)
        {
            return GetUserAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact records for all users that are members of the team.
        /// Results are sorted alphabetically and limited to 2000.
        /// For more results use the /users endpoint.
        /// </summary>
        /// <param name="gid"></param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetUsersInTeam(string gid, string offset = "")
        {
            return GetUsersInTeamAsync(gid, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact records for all users in the specified workspace or organization.
        /// Results are sorted alphabetically and limited to 2000.
        /// For more results use the /users endpoint.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetUsersInWorkspaceOrOrganization(string gid, string offset = "")
        {
            return GetUsersInWorkspaceOrOrganizationAsync(gid, offset).GetAwaiter().GetResult();
        }

        #endregion

        #region User Taks Lists

        /// <summary>
        /// Returns the full record for a user task list.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the user task list.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaUserTaskList> GetUserTaskList(string gid)
        {
            return GetUserTaskListAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the full record for a user's task list.
        /// </summary>
        /// <param name="user">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <param name="workspace">The workspace in which to get the user task list.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaUserTaskList> GetUserTaskList(string user, string workspace)
        {
            return GetUserTaskListAsync(user, workspace).GetAwaiter().GetResult();
        }

        #endregion

        #region Workspaces

        /// <summary>
        /// Returns the compact records for all workspaces visible to the authorized user.
        /// </summary>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetWorkspaces(int limit = 0, string offset = "")
        {
            return GetWorkspacesAsync(limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the full workspace record for a single workspace.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaWorkspace> GetWorkspace(string gid)
        {
            return GetWorkspaceAsync(gid).GetAwaiter().GetResult();
        }

        #endregion

        #region Teams

        /// <summary>
        /// Returns the full record for a single team.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the team.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaTeam> GetTeam(string gid)
        {
            return GetTeamAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact records for all teams in the workspace visible to the authorized user.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetTeamsInWorkspace(string gid, int limit = 0, string offset = "")
        {
            return GetTeamsInWorkspaceAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact records for all teams to which the given user is assigned.
        /// </summary>
        /// <param name="gid">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <param name="organization">The workspace or organization to filter teams on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetTeamsForUser(string gid, string organization, int limit = 0, string offset = "")
        {
            return GetTeamsForUserAsync(gid, organization, limit, offset).GetAwaiter().GetResult();
        }

        #endregion

        #region Projects

        /// <summary>
        /// Returns the compact project records for some filtered set of projects.
        /// Use one or more of the parameters provided to filter the projects returned.
        /// Note: This endpoint may timeout for large domains. Try filtering by team!
        /// </summary>
        /// <param name="workspace">The workspace or organization ID to filter users on.</param>
        /// <param name="team">The team ID to filter users on.</param>
        /// <param name="archived">Only return projects whose archived field takes on the value of this parameter.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetProjects(string workspace = "", string team = "", bool archived = false, int limit = 0, string offset = "")
        {
            return GetProjectsAsync(workspace, team, archived, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the complete project record for a single project.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaProject> GetProject(string gid)
        {
            return GetProjectAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact project records for all projects in the workspace.
        /// Note: This endpoint may timeout for large domains.
        /// Prefer the /teams/{team_gid}/projects endpoint.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <param name="archived">Only return projects whose archived field takes on the value of this parameter.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetProjectsInWorkspace(string gid, bool archived = false, int limit = 0, string offset = "")
        {
            return GetProjectsInWorkspaceAsync(gid, archived, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact project records for all projects in the team.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the team.</param>
        /// <param name="archived">Only return projects whose archived field takes on the value of this parameter.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetTeamProjects(string gid, bool archived = false, int limit = 0, string offset = "")
        {
            return GetTeamProjectsAsync(gid, archived, limit, offset).GetAwaiter().GetResult();
        }

        #endregion

        #region Custom Fields

        /// <summary>
        /// Since custom fields can be defined for one of a number of types, and these types have different data and behaviors,
        /// there are fields that are relevant to a particular type. For instance, as noted above,
        /// enum_options is only relevant for the enum type and defines the set of choices that the enum could represent.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the custom field.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaCustomField> GetCustomField(string gid)
        {
            return GetCustomFieldAsync(gid).GetAwaiter().GetResult();
        }

        #endregion

        #region Custom Field Settings

        /// <summary>
        /// Returns a list of all of the custom fields settings on a project, in compact form.
        /// Note that, as in all queries to collections which return compact representation,
        /// opt_fields can be used to include more data than is returned in the compact representation.
        /// See the getting started guide on input/output options for more information.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaCustomFieldSetting>> GetProjectCustomFieldSetting(string gid, int limit = 0, string offset = "")
        {
            return GetProjectCustomFieldSettingAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        #endregion



        #region Status Updates

        /// <summary>
        /// Returns the complete record for a single status update.
        /// </summary>
        /// <param name="gid">The status update to get.</param>
        /// <returns></returns>
        public string GetStatusUpdates(string gid)
        {
            return GetStatusUpdatesAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact status update records for all updates on the object.
        /// </summary>
        /// <param name="gid">Globally unique identifier for object to fetch statuses from.</param>
        /// <param name="createdSince">Only return statuses that have been created since the given time.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>

        /// <returns></returns>
        public string GetStatusUpdatesFromObject(string gid, DateTime? createdSince = null, int limit = 0, string offset = "")
        {
            return GetStatusUpdatesFromObjectAsync(gid, createdSince, limit, offset).GetAwaiter().GetResult();
        }


        #endregion

        #region Tasks


        #region Get

        /// <summary>
        /// Returns the compact task records for some filtered set of tasks.
        /// Use one or more of the parameters provided to filter the tasks returned.
        /// You must specify a project or tag if you do not specify assignee and workspace.
        /// </summary>
        /// <param name="assignee">	The assignee to filter tasks on.</param>
        /// <param name="project">The project to filter tasks on.</param>
        /// <param name="section">The section to filter tasks on.</param>
        /// <param name="workspace">The workspace to filter tasks on.</param>
        /// <param name="completedSince">Only return tasks that are either incomplete or that have been completed since this time.</param>
        /// <param name="modifiedSince">Only return tasks that have been modified since the given time.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetTasks(string assignee = "", string project = "", string section = "", string workspace = ""
             , DateTime? completedSince = null, DateTime? modifiedSince = null, int limit = 0, string offset = "")
        {
            return GetTasksAsync(assignee, project, section, workspace, completedSince, modifiedSince, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the complete task record for a single task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaTask> GetTask(string gid)
        {
            return GetTaskAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns a compact representation of all of the subtasks of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetSubtasksFromTask(string gid, int limit = 0, string offset = "")
        {
            return GetSubtasksFromTaskAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact task records for all tasks within the given project, ordered by their priority within the project.
        /// Tasks can exist in more than one project at a time.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetTasksFromProject(string gid, int limit = 0, string offset = "")
        {
            return GetTasksFromProjectAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact representations of all of the dependencies of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetDependenciesFromTask(string gid, int limit = 0, string offset = "")
        {
            return GetDependenciesFromTaskAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact representations of all of the dependents of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetDependentsFromTask(string gid, int limit = 0, string offset = "")
        {
            return GetDependentsFromTaskAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Board view only: Returns the compact section records for all tasks within the given section.
        /// </summary>
        /// <param name="gid">The globally unique identifier for the section.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetTasksFromSection(string gid, int limit = 0, string offset = "")
        {
            return GetTasksFromSectionAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        #endregion

        #region Create

        /// <summary>
        /// Creating a new task is as easy as POSTing to the /tasks endpoint with a data block containing the fields you’d like to set on the task.
        /// Any unspecified fields will take on default values.
        /// Every task is required to be created in a specific workspace, and this workspace cannot be changed once set.
        /// The workspace need not be set explicitly if you specify projects or a parent task instead.
        /// </summary>
        /// <param name="req">The task to create.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaTask> CreateTask(AsanaRequest<PushAsanaTask> req)
        {
            return CreateTaskAsync(req).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Creates a new subtask and adds it to the parent task. Returns the full record for the newly created subtask.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">The new subtask to create.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaTask> CreateSubTask(string gid, AsanaRequest<PushAsanaTask> req)
        {
            return CreateSubTaskAsync(gid, req).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Creates and returns a job that will asynchronously handle the duplication.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">Describes the duplicate's name and the fields that will be duplicated.</param>
        /// <returns></returns>
        public AsanaResponse<DuplicateAsanaTask> DuplicateTask(string gid, AsanaRequest<PushDuplicateAsanaTask> req)
        {
            return DuplicateTaskAsync(gid, req).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Adds the task to the specified project, in the optional location specified.
        /// If no location arguments are given, the task will be added to the end of the project.
        ///
        /// addProject can also be used to reorder a task within a project or section that already contains it.
        ///
        /// At most one of insert_before, insert_after, or section should be specified.
        /// Inserting into a section in an non-order-dependent way can be done by specifying section,
        /// otherwise, to insert within a section in a particular place,
        /// specify insert_before or insert_after and a task within the section to anchor the position of this task.
        ///
        /// Returns an empty data block.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">The project to add the task to.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaBase> AddProjectToTask(string gid, object req)
        {
            return AddProjectToTaskAsync(gid, req).GetAwaiter().GetResult();
        }

        #endregion

        #region Update

        /// <summary>
        /// A specific, existing task can be updated by making a PUT request on the URL for that task.
        /// Only the fields provided in the data block will be updated;
        /// any unspecified fields will remain unchanged.
        /// 
        /// When using this method, it is best to specify only those fields you wish to change,
        /// or else you may overwrite changes made by another user since you last retrieved the task.
        /// 
        /// Returns the complete updated task record.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">The task to update.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaTask> UpdateTask(string gid, AsanaRequest<PushAsanaTask> req)
        {
            return UpdateTaskAsync(gid, req).GetAwaiter().GetResult();
        }

        #endregion


        #endregion

        #region Stories

        /// <summary>
        /// Returns the full record for a single story.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the story.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaStoryDetail> GetStory(string gid, int limit = 0, string offset = "")
        {
            return GetStoryAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact records for all stories on the task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaStory>> GetStoriesFromTask(string gid, int limit = 0, string offset = "")
        {
            return GetStoriesFromTaskAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        #endregion

        #region Attachments

        /// <summary>
        /// Get the full record for a single attachment.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the attachment.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaAttachment> GetAttachment(string gid)
        {
            return GetAttachmentAsync(gid).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the compact records for all attachments on the task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaBase>> GetAttachmentsForTask(string gid, int limit = 0, string offset = "")
        {
            return GetAttachmentsForTaskAsync(gid, limit, offset).GetAwaiter().GetResult();
        }

        #endregion

        #region Webhoocks

        /// <summary>
        /// Get the compact representation of all webhooks your app has registered for the authenticated user in the given workspace.
        /// </summary>
        /// <param name="gid">The workspace to query for webhooks in.</param>
        /// <param name="resource">	Only return webhooks for the given resource.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public AsanaResponse<IEnumerable<AsanaWebhook>> GetWebhooksForWorkspace(string gid, string resource = "", int limit = 0, string offset = "")
        {
            return GetWebhooksForWorkspaceAsync(gid, resource, limit, offset).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Returns the full record for the given webhook.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the webhook.</param>
        /// <returns></returns>
        public AsanaResponse<AsanaWebhookDetail> GetWebhook(string gid)
        {
            return GetWebhookAsync(gid).GetAwaiter().GetResult();
        }

        public AsanaResponse<AsanaWebhookDetail> EstablishWebhook(AsanaRequest<PushAsanaWebhook> req)
        {
            return EstablishWebhookAsync(req).GetAwaiter().GetResult();
        }

        #endregion


        #endregion


        #region Async


        #region Users

        /// <summary>
        /// Get information about our own account
        /// </summary>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaUser>> GetMeAsync()
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest("/users/me", httpRequestMessage).ConfigureAwait(false);
            var me = JsonConvert.DeserializeObject<AsanaResponse<AsanaUser>>(ContentToString(response.Content));
            return me;
        }

        /// <summary>
        /// Returns the user records for all users in all workspaces and organizations accessible to the authenticated user.
        /// Accepts an optional workspace ID parameter.
        /// Results are sorted by user ID.
        /// </summary>
        /// <param name="workspace">The workspace or organization ID to filter users on.</param>
        /// <param name="team">The team ID to filter users on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetUsersAsync(string workspace = "", string team = "", int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrEmpty(workspace)) queryString.Add(nameof(workspace), workspace);
            if (!string.IsNullOrEmpty(team)) queryString.Add(nameof(team), team);
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/users{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            var users = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return users;
        }

        /// <summary>
        /// Returns the full user record for the single user with the provided ID.
        /// </summary>
        /// <param name="gid">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaUser>> GetUserAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/users/{gid}", httpRequestMessage).ConfigureAwait(false);
            var user = JsonConvert.DeserializeObject<AsanaResponse<AsanaUser>>(ContentToString(response.Content));
            return user;
        }

        /// <summary>
        /// Returns the compact records for all users that are members of the team.
        /// Results are sorted alphabetically and limited to 2000.
        /// For more results use the /users endpoint.
        /// </summary>
        /// <param name="gid"></param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetUsersInTeamAsync(string gid, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/teams/{gid}/users{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            var usersInTeam = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return usersInTeam;
        }

        /// <summary>
        /// Returns the compact records for all users in the specified workspace or organization.
        /// Results are sorted alphabetically and limited to 2000.
        /// For more results use the /users endpoint.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetUsersInWorkspaceOrOrganizationAsync(string gid, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/workspaces/{gid}/users{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            var users = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return users;
        }

        #endregion

        #region User Taks Lists

        /// <summary>
        /// Returns the full record for a user task list.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the user task list.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaUserTaskList>> GetUserTaskListAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/user_task_lists/{gid}", httpRequestMessage).ConfigureAwait(false);
            var userTaskList = JsonConvert.DeserializeObject<AsanaResponse<AsanaUserTaskList>>(ContentToString(response.Content));
            return userTaskList;
        }

        /// <summary>
        /// Returns the full record for a user's task list.
        /// </summary>
        /// <param name="user">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <param name="workspace">The workspace in which to get the user task list.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaUserTaskList>> GetUserTaskListAsync(string user, string workspace)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/users/{user}/user_task_list?workspace={workspace}", httpRequestMessage).ConfigureAwait(false);
            var userTaskList = JsonConvert.DeserializeObject<AsanaResponse<AsanaUserTaskList>>(ContentToString(response.Content));
            return userTaskList;
        }

        #endregion

        #region Workspaces

        /// <summary>
        /// Returns the compact records for all workspaces visible to the authorized user.
        /// </summary>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetWorkspacesAsync(int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/workspaces{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var workspaces = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return workspaces;
        }

        /// <summary>
        /// Returns the full workspace record for a single workspace.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaWorkspace>> GetWorkspaceAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/workspaces/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var workspace = JsonConvert.DeserializeObject<AsanaResponse<AsanaWorkspace>>(ContentToString(response.Content));
            return workspace;
        }

        #endregion

        #region Teams

        /// <summary>
        /// Returns the full record for a single team.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the team.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaTeam>> GetTeamAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/teams/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var team = JsonConvert.DeserializeObject<AsanaResponse<AsanaTeam>>(ContentToString(response.Content));
            return team;
        }

        /// <summary>
        /// Returns the compact records for all teams in the workspace visible to the authorized user.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTeamsInWorkspaceAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/workspaces/{gid}/teams{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var teams = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return teams;
        }

        /// <summary>
        /// Returns the compact records for all teams to which the given user is assigned.
        /// </summary>
        /// <param name="gid">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <param name="organization">The workspace or organization to filter teams on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTeamsForUserAsync(string gid, string organization, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            queryString.Add(nameof(organization), organization);
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/users/{gid}/teams{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);
            var teams = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return teams;
        }

        #endregion

        #region Projects

        /// <summary>
        /// Returns the compact project records for some filtered set of projects.
        /// Use one or more of the parameters provided to filter the projects returned.
        /// Note: This endpoint may timeout for large domains. Try filtering by team!
        /// </summary>
        /// <param name="workspace">The workspace or organization ID to filter users on.</param>
        /// <param name="team">The team ID to filter users on.</param>
        /// <param name="archived">Only return projects whose archived field takes on the value of this parameter.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetProjectsAsync(string workspace = "", string team = "", bool archived = false, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrEmpty(workspace)) queryString.Add(nameof(workspace), workspace);
            if (!string.IsNullOrEmpty(team)) queryString.Add(nameof(team), team);
            if (archived) queryString.Add(nameof(archived), "true");
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/projects{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);
            var projects = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return projects;
        }

        /// <summary>
        /// Returns the complete project record for a single project.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaProject>> GetProjectAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/projects/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var project = JsonConvert.DeserializeObject<AsanaResponse<AsanaProject>>(ContentToString(response.Content));
            return project;
        }

        /// <summary>
        /// Returns the compact project records for all projects in the workspace.
        /// Note: This endpoint may timeout for large domains.
        /// Prefer the /teams/{team_gid}/projects endpoint.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <param name="archived">Only return projects whose archived field takes on the value of this parameter.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetProjectsInWorkspaceAsync(string gid, bool archived = false, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (archived) queryString.Add(nameof(archived), "true");
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/workspaces/{gid}/projects{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            var projects = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return projects;
        }

        /// <summary>
        /// Returns the compact project records for all projects in the team.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the team.</param>
        /// <param name="archived">Only return projects whose archived field takes on the value of this parameter.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTeamProjectsAsync(string gid, bool archived = false, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (archived) queryString.Add(nameof(archived), "true");
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/teams/{gid}/projects{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            var projects = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return projects;
        }

        #endregion

        #region Custom Fields

        /// <summary>
        /// Since custom fields can be defined for one of a number of types, and these types have different data and behaviors,
        /// there are fields that are relevant to a particular type. For instance, as noted above,
        /// enum_options is only relevant for the enum type and defines the set of choices that the enum could represent.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the custom field.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaCustomField>> GetCustomFieldAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/custom_fields/{gid}", httpRequestMessage).ConfigureAwait(false);
            var fields = JsonConvert.DeserializeObject<AsanaResponse<AsanaCustomField>>(ContentToString(response.Content));
            return fields;
        }

        #endregion


        #region Custom Field Settings

        /// <summary>
        /// Returns a list of all of the custom fields settings on a project, in compact form.
        /// Note that, as in all queries to collections which return compact representation,
        /// opt_fields can be used to include more data than is returned in the compact representation.
        /// See the getting started guide on input/output options for more information.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaCustomFieldSetting>>> GetProjectCustomFieldSettingAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/projects/{gid}/custom_field_settings{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            var fields = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaCustomFieldSetting>>>(ContentToString(response.Content));
            return fields;
        }

        #endregion

        #region Status Updates

        /// <summary>
        /// Returns the complete record for a single status update.
        /// </summary>
        /// <param name="gid">The status update to get.</param>
        /// <returns></returns>
        public async Task<string> GetStatusUpdatesAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/status_updates/{gid}", httpRequestMessage).ConfigureAwait(false);
            string statusUpdates = ContentToString(response.Content);
            return statusUpdates;
        }

        /// <summary>
        /// Returns the compact status update records for all updates on the object.
        /// </summary>
        /// <param name="gid">Globally unique identifier for object to fetch statuses from.</param>
        /// <param name="createdSince">Only return statuses that have been created since the given time.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<string> GetStatusUpdatesFromObjectAsync(string gid, DateTime? createdSince = null, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            queryString.Add("parent", gid);
            if (createdSince != null) queryString.Add("created_since ", $"{createdSince.Value:yyyy-MM-dd}");
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/status_updates{ToQueryString(queryString)}", httpRequestMessage).ConfigureAwait(false);
            string statusUpdates = ContentToString(response.Content);
            return statusUpdates;
        }


        #endregion

        #region Tasks


        #region Get

        /// <summary>
        /// Returns the compact task records for some filtered set of tasks.
        /// Use one or more of the parameters provided to filter the tasks returned.
        /// You must specify a project or tag if you do not specify assignee and workspace.
        /// </summary>
        /// <param name="assignee">	The assignee to filter tasks on.</param>
        /// <param name="project">The project to filter tasks on.</param>
        /// <param name="section">The section to filter tasks on.</param>
        /// <param name="workspace">The workspace to filter tasks on.</param>
        /// <param name="completedSince">Only return tasks that are either incomplete or that have been completed since this time.</param>
        /// <param name="modifiedSince">Only return tasks that have been modified since the given time.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTasksAsync(string assignee = "", string project = "", string section = "", string workspace = ""
            , DateTime? completedSince = null, DateTime? modifiedSince = null, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrEmpty(assignee)) queryString.Add(nameof(assignee), assignee);
            if (!string.IsNullOrEmpty(project)) queryString.Add(nameof(project), project);
            if (!string.IsNullOrEmpty(section)) queryString.Add(nameof(section), section);
            if (!string.IsNullOrEmpty(workspace)) queryString.Add(nameof(workspace), workspace);
            if (completedSince != null) queryString.Add("completed_since", $"{completedSince.Value:yyyy-MM-dd}");
            if (modifiedSince != null) queryString.Add("modified_since", $"{modifiedSince.Value:yyyy-MM-dd}");
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/tasks{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var tasks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return tasks;
        }

        /// <summary>
        /// Returns the complete task record for a single task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaTask>> GetTaskAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/tasks/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var task = JsonConvert.DeserializeObject<AsanaResponse<AsanaTask>>(ContentToString(response.Content));
            return task;
        }

        /// <summary>
        /// Returns a compact representation of all of the subtasks of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetSubtasksFromTaskAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/tasks/{gid}/subtasks{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var subtasks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return subtasks;
        }

        /// <summary>
        /// Returns the compact task records for all tasks within the given project, ordered by their priority within the project.
        /// Tasks can exist in more than one project at a time.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTasksFromProjectAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/projects/{gid}/tasks{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var tasks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return tasks;
        }

        /// <summary>
        /// Returns the compact representations of all of the dependencies of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetDependenciesFromTaskAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/tasks/{gid}/dependencies{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var dependencies = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return dependencies;
        }

        /// <summary>
        /// Returns the compact representations of all of the dependents of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetDependentsFromTaskAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/tasks/{gid}/dependents{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var dependents = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return dependents;
        }

        /// <summary>
        /// Board view only: Returns the compact section records for all tasks within the given section.
        /// </summary>
        /// <param name="gid">The globally unique identifier for the section.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTasksFromSectionAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/sections/{gid}/tasks{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var tasks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return tasks;
        }

        #endregion

        #region Create

        /// <summary>
        /// Creating a new task is as easy as POSTing to the /tasks endpoint with a data block containing the fields you’d like to set on the task.
        /// Any unspecified fields will take on default values.
        /// Every task is required to be created in a specific workspace, and this workspace cannot be changed once set.
        /// The workspace need not be set explicitly if you specify projects or a parent task instead.
        /// </summary>
        /// <param name="req">The task to create.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaTask>> CreateTaskAsync(AsanaRequest<PushAsanaTask> req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = HttpMethod.Post,
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/tasks", httpRequestMessage)
                .ConfigureAwait(false);

            var task = JsonConvert.DeserializeObject<AsanaResponse<AsanaTask>>(ContentToString(response.Content));
            return task;
        }

        /// <summary>
        /// Creates a new subtask and adds it to the parent task. Returns the full record for the newly created subtask.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">The new subtask to create.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaTask>> CreateSubTaskAsync(string gid, AsanaRequest<PushAsanaTask> req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = HttpMethod.Post,
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/tasks/{gid}/subtasks", httpRequestMessage)
                .ConfigureAwait(false);

            var task = JsonConvert.DeserializeObject<AsanaResponse<AsanaTask>>(ContentToString(response.Content));
            return task;
        }

        /// <summary>
        /// Creates and returns a job that will asynchronously handle the duplication.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">Describes the duplicate's name and the fields that will be duplicated.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<DuplicateAsanaTask>> DuplicateTaskAsync(string gid, AsanaRequest<PushDuplicateAsanaTask> req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = HttpMethod.Post,
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/tasks/{gid}/duplicate", httpRequestMessage)
                .ConfigureAwait(false);

            var duplicateTask = JsonConvert.DeserializeObject<AsanaResponse<DuplicateAsanaTask>>(ContentToString(response.Content));
            return duplicateTask;
        }

        /// <summary>
        /// Adds the task to the specified project, in the optional location specified.
        /// If no location arguments are given, the task will be added to the end of the project.
        ///
        /// addProject can also be used to reorder a task within a project or section that already contains it.
        ///
        /// At most one of insert_before, insert_after, or section should be specified.
        /// Inserting into a section in an non-order-dependent way can be done by specifying section,
        /// otherwise, to insert within a section in a particular place,
        /// specify insert_before or insert_after and a task within the section to anchor the position of this task.
        ///
        /// Returns an empty data block.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">The project to add the task to.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaBase>> AddProjectToTaskAsync(string gid, object req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = HttpMethod.Post,
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/tasks/{gid}/addProject", httpRequestMessage)
                .ConfigureAwait(false);

            var emptyResp = JsonConvert.DeserializeObject<AsanaResponse<AsanaBase>>(ContentToString(response.Content));
            return emptyResp;
        }

        #endregion

        #region Update

        /// <summary>
        /// A specific, existing task can be updated by making a PUT request on the URL for that task.
        /// Only the fields provided in the data block will be updated;
        /// any unspecified fields will remain unchanged.
        /// 
        /// When using this method, it is best to specify only those fields you wish to change,
        /// or else you may overwrite changes made by another user since you last retrieved the task.
        /// 
        /// Returns the complete updated task record.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="req">The task to update.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaTask>> UpdateTaskAsync(string gid, AsanaRequest<PushAsanaTask> req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = HttpMethod.Put,
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/tasks/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var task = JsonConvert.DeserializeObject<AsanaResponse<AsanaTask>>(ContentToString(response.Content));
            return task;
        }

        #endregion


        #endregion

        #region Stories

        /// <summary>
        /// Returns the full record for a single story.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the story.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaStoryDetail>> GetStoryAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/stories/{gid}{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var story = JsonConvert.DeserializeObject<AsanaResponse<AsanaStoryDetail>>(ContentToString(response.Content));
            return story;
        }

        /// <summary>
        /// Returns the compact records for all stories on the task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaStory>>> GetStoriesFromTaskAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/tasks/{gid}/stories{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var stories = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaStory>>>(ContentToString(response.Content));
            return stories;
        }

        #endregion

        #region Attachments

        /// <summary>
        /// Get the full record for a single attachment.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the attachment.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaAttachment>> GetAttachmentAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/attachments/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var attachment = JsonConvert.DeserializeObject<AsanaResponse<AsanaAttachment>>(ContentToString(response.Content));
            return attachment;
        }

        /// <summary>
        /// Returns the compact records for all attachments on the task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetAttachmentsForTaskAsync(string gid, int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/tasks/{gid}/attachments{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var attachments = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return attachments;
        }

        #endregion

        #region Webhoocks

        /// <summary>
        /// Get the compact representation of all webhooks your app has registered for the authenticated user in the given workspace.
        /// </summary>
        /// <param name="gid">The workspace to query for webhooks in.</param>
        /// <param name="resource">	Only return webhooks for the given resource.</param>
        /// <param name="limit">Results per page.</param>
        /// <param name="offset">Offset token.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaWebhook>>> GetWebhooksForWorkspaceAsync(string gid, string resource = "", int limit = 0, string offset = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };
            var queryString = HttpUtility.ParseQueryString(string.Empty);

            queryString.Add("workspace", gid);
            if (!string.IsNullOrEmpty(resource)) queryString.Add(nameof(resource), resource);
            if (limit > 0) queryString.Add(nameof(limit), limit.ToString());
            if (!string.IsNullOrEmpty(offset)) queryString.Add(nameof(offset), offset);

            var response = await SendRequest($"/webhooks?{ToQueryString(queryString)}", httpRequestMessage)
                .ConfigureAwait(false);

            var webhooks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaWebhook>>>(ContentToString(response.Content));
            return webhooks;
        }

        /// <summary>
        /// Returns the full record for the given webhook.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the webhook.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaWebhookDetail>> GetWebhookAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/webhooks/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var webhook = JsonConvert.DeserializeObject<AsanaResponse<AsanaWebhookDetail>>(ContentToString(response.Content));
            return webhook;
        }

        public async Task<AsanaResponse<AsanaWebhookDetail>> EstablishWebhookAsync(AsanaRequest<PushAsanaWebhook> req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = HttpMethod.Post,
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/webhooks", httpRequestMessage)
                .ConfigureAwait(false);

            var webhook = JsonConvert.DeserializeObject<AsanaResponse<AsanaWebhookDetail>>(ContentToString(response.Content));
            return webhook;
        }


        public async Task<AsanaResponse<AsanaBase>> DeleteWebhookAsync(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Delete };

            var response = await SendRequest($"/webhooks/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            var webhook = JsonConvert.DeserializeObject<AsanaResponse<AsanaBase>>(ContentToString(response.Content));
            return webhook;
        }

        #endregion

        #endregion

        #region Help Methods

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_token}");
                requestBody.RequestUri = new Uri(BaseUrl + url);
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                return response;
            }
        }


        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private static byte[] RequestBodyToBytes(HttpRequestMessage requestBody)
        {
            return requestBody.Content == null ?
                new byte[] { } : requestBody.Content.ReadAsByteArrayAsync().Result;
        }

        private static string ToQueryString(NameValueCollection nvc)
        {
            var array = (
                from key in nvc.AllKeys
                from value in nvc.GetValues(key)
                select string.Format(
            "{0}={1}",
            HttpUtility.UrlEncode(key),
            HttpUtility.UrlEncode(value))
                ).ToArray();
            return "?" + string.Join("&", array);
        }

        #endregion
    }
}
