#region using

using Asana.Api.Models.DTO;
using Newtonsoft.Json;
using System;
using System.Collections;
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


        #region Users

        /// <summary>
        /// Get information about our own account
        /// </summary>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaUser>> GetMe()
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
        /// <returns></returns>
        public async Task<string> GetUsers()
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest("/users", httpRequestMessage).ConfigureAwait(false);
            var requestEmailCode = ContentToString(response.Content);
            return requestEmailCode;
        }

        /// <summary>
        /// Returns the full user record for the single user with the provided ID.
        /// </summary>
        /// <param name="gid">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaUser>> GetUser(string gid)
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
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetUsersInTeam(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/teams/{gid}/users", httpRequestMessage).ConfigureAwait(false);
            var usersInTeam = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return usersInTeam;
        }

        /// <summary>
        /// Returns the compact records for all users in the specified workspace or organization.
        /// Results are sorted alphabetically and limited to 2000.
        /// For more results use the /users endpoint.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <returns></returns>
        public async Task<string> GetUsersInWorkspaceOrOrganization(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/workspaces/{gid}/users", httpRequestMessage).ConfigureAwait(false);
            var usersInWorkspaceOrOrganization = ContentToString(response.Content);
            return usersInWorkspaceOrOrganization;
        }

        #endregion

        #region User Taks Lists

        /// <summary>
        /// Returns the full record for a user task list.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the user task list.</param>
        /// <returns></returns>
        public async Task<string> GetUserTaskList(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/user_task_lists/{gid}", httpRequestMessage).ConfigureAwait(false);
            var userTaskList = ContentToString(response.Content);
            return userTaskList;
        }

        /// <summary>
        /// Returns the full record for a user's task list.
        /// </summary>
        /// <param name="user">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <param name="workspace">The workspace in which to get the user task list.</param>
        /// <returns></returns>
        public async Task<string> GetUserTaskList(string user, string workspace)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/users/{user}/user_task_list?workspace={workspace}", httpRequestMessage).ConfigureAwait(false);
            var userTaskList = ContentToString(response.Content);
            return userTaskList;
        }

        #endregion

        #region Workspaces

        /// <summary>
        /// Returns the compact records for all workspaces visible to the authorized user.
        /// </summary>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetWorkspaces()
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest("/workspaces", httpRequestMessage)
                .ConfigureAwait(false);

            var workspaces = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return workspaces;
        }

        /// <summary>
        /// Returns the full workspace record for a single workspace.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the workspace or organization.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaWorkspace>> GetWorkspace(string gid)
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
        public async Task<AsanaResponse<AsanaTeam>> GetTeam(string gid)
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
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTeamsInWorkspace(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/workspaces/{gid}/teams", httpRequestMessage)
                .ConfigureAwait(false);

            var teams = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return teams;
        }

        /// <summary>
        /// Returns the compact records for all teams to which the given user is assigned.
        /// </summary>
        /// <param name="gid">A string identifying a user. This can either be the string "me", an email, or the gid of a user.</param>
        /// <returns></returns>
        public async Task<string> GetTeamsForUser(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/users/{gid}/teams", httpRequestMessage)
                .ConfigureAwait(false);

            string teams = ContentToString(response.Content);
            return teams;
        }

        #endregion

        #region Projects

        /// <summary>
        /// Returns the compact project records for some filtered set of projects.
        /// Use one or more of the parameters provided to filter the projects returned.
        /// Note: This endpoint may timeout for large domains. Try filtering by team!
        /// </summary>
        /// <returns></returns>
        public async Task<string> GetProjects()
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest("/projects", httpRequestMessage)
                .ConfigureAwait(false);

            string projects = ContentToString(response.Content);
            return projects;
        }

        /// <summary>
        /// Returns the complete project record for a single project.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<AsanaProject>> GetProject(string gid)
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
        /// <returns></returns>
        public async Task<string> GetProjectsInWorkspace(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/workspaces/{gid}/projects", httpRequestMessage)
                .ConfigureAwait(false);

            var projects = ContentToString(response.Content);
            return projects;
        }

        /// <summary>
        /// Returns the compact project records for all projects in the team.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the team.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTeamProjects(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/teams/{gid}/projects", httpRequestMessage)
                .ConfigureAwait(false);

            var projects = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return projects;
        }

        #endregion

        #region Status Updates

        /// <summary>
        /// Returns the complete record for a single status update.
        /// </summary>
        /// <param name="gid">The status update to get.</param>
        /// <returns></returns>
        public async Task<string> GetStatusUpdates(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/status_updates/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            string statusUpdates = ContentToString(response.Content);
            return statusUpdates;
        }

        /// <summary>
        /// Returns the compact status update records for all updates on the object.
        /// </summary>
        /// <param name="gid">Globally unique identifier for object to fetch statuses from.</param>
        /// <returns></returns>
        public async Task<string> GetStatusUpdatesFromObject(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/status_updates?parent={gid}", httpRequestMessage)
                .ConfigureAwait(false);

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
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTasks(string assignee = "", string project = "", string section = "", string workspace = "")
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var queryString = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrEmpty(assignee)) queryString.Add(nameof(assignee), assignee);
            if (!string.IsNullOrEmpty(project)) queryString.Add(nameof(project), project);
            if (!string.IsNullOrEmpty(section)) queryString.Add(nameof(section), section);
            if (!string.IsNullOrEmpty(workspace)) queryString.Add(nameof(workspace), workspace);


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
        public async Task<AsanaResponse<AsanaTask>> GetTask(string gid)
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
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetSubtasksFromTask(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/tasks/{gid}/subtasks", httpRequestMessage)
                .ConfigureAwait(false);

            var subtasks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return subtasks;
        }

        /// <summary>
        /// Returns the compact task records for all tasks within the given project, ordered by their priority within the project.
        /// Tasks can exist in more than one project at a time.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the project.</param>
        /// <returns></returns>
        public async Task<AsanaResponse<IEnumerable<AsanaBase>>> GetTasksFromProject(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/projects/{gid}/tasks", httpRequestMessage)
                .ConfigureAwait(false);

            var tasks = JsonConvert.DeserializeObject<AsanaResponse<IEnumerable<AsanaBase>>>(ContentToString(response.Content));
            return tasks;
        }

        /// <summary>
        /// Returns the compact representations of all of the dependents of a task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <returns></returns>
        public async Task<string> GetDependentsFromTask(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/tasks/{gid}/dependents", httpRequestMessage)
                .ConfigureAwait(false);

            string dependents = ContentToString(response.Content);
            return dependents;
        }

        /// <summary>
        /// Board view only: Returns the compact section records for all tasks within the given section.
        /// </summary>
        /// <param name="gid">The globally unique identifier for the section.</param>
        /// <returns></returns>
        public async Task<string> GetTasksFromSection(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/sections/{gid}/tasks", httpRequestMessage)
                .ConfigureAwait(false);

            string tasks = ContentToString(response.Content);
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
        public async Task<AsanaResponse<AsanaTask>> CreateTask(AsanaRequest<PushAsanaTask> req)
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
        public async Task<AsanaResponse<AsanaTask>> CreateSubTask(string gid, AsanaRequest<PushAsanaTask> req)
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
        public async Task<AsanaResponse<DuplicateAsanaTask>> DuplicateTask(string gid, AsanaRequest<PushDuplicateAsanaTask> req)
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
        public async Task<AsanaResponse<AsanaBase>> AddProjectToTask(string gid, object req)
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
        public async Task<AsanaResponse<AsanaTask>> UpdateTask(string gid, AsanaRequest<PushAsanaTask> req)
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
        /// <returns></returns>
        public async Task<string> GetStory(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/stories/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            string story = ContentToString(response.Content);
            return story;
        }

        /// <summary>
        /// Returns the compact records for all stories on the task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <returns></returns>
        public async Task<string> GetStoriesFromTask(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/tasks/{gid}/stories", httpRequestMessage)
                .ConfigureAwait(false);

            string stories = ContentToString(response.Content);
            return stories;
        }

        #endregion

        #region Attachments

        /// <summary>
        /// Get the full record for a single attachment.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the attachment.</param>
        /// <returns></returns>
        public async Task<string> GetAttachment(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/attachments/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            string attachment = ContentToString(response.Content);
            return attachment;
        }

        /// <summary>
        /// Returns the compact records for all attachments on the task.
        /// </summary>
        /// <param name="gid">The task to operate on.</param>
        /// <returns></returns>
        public async Task<string> GetAttachmentsForTask(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/tasks/{gid}/attachments", httpRequestMessage)
                .ConfigureAwait(false);

            string attachments = ContentToString(response.Content);
            return attachments;
        }

        #endregion

        #region Webhoocks

        /// <summary>
        /// Get the compact representation of all webhooks your app has registered for the authenticated user in the given workspace.
        /// </summary>
        /// <param name="gid">The workspace to query for webhooks in.</param>
        /// <returns></returns>
        public async Task<string> GetWebhooksForWorkspace(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/webhooks?workspace={gid}", httpRequestMessage)
                .ConfigureAwait(false);

            string webhooks = ContentToString(response.Content);
            return webhooks;
        }

        /// <summary>
        /// Returns the full record for the given webhook.
        /// </summary>
        /// <param name="gid">Globally unique identifier for the webhook.</param>
        /// <returns></returns>
        public async Task<string> GetWebhook(string gid)
        {
            var httpRequestMessage = new HttpRequestMessage { Method = HttpMethod.Get };

            var response = await SendRequest($"/webhooks/{gid}", httpRequestMessage)
                .ConfigureAwait(false);

            string webhook = ContentToString(response.Content);
            return webhook;
        }

        public async Task<string> EstablishWebhook(object req)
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

            string webhook = ContentToString(response.Content);
            return webhook;
        }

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
