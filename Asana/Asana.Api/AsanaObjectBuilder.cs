using Asana.Api.Models;
using Asana.Api.Models.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Asana.Api
{
    public class AsanaObjectBuilder
    {
        private readonly AsanaApiClient _asanaApiClient;

        public AsanaObjectBuilder(AsanaApiClient asanaApiClient)
        {
            _asanaApiClient = asanaApiClient;
        }


        public async Task<Project> GetProjectDetails(string gid, bool includeTasks = false, bool includeTaskDetails = false)
        {
            var project = new Project();

            var asanaProject = await _asanaApiClient.GetProjectAsync(gid);
            CheckResponseForErrors(asanaProject);

            project.ProjectDetail = asanaProject.Data;

            if (includeTasks)
            {
                project.Tasks = new List<AsanaBase>();

                var tasksForProject = await _asanaApiClient.GetTasksFromProjectAsync(gid);
                CheckResponseForErrors(tasksForProject);
                project.Tasks = tasksForProject.Data;
                if (includeTaskDetails)
                {
                    project.TasksDetails = new List<AsanaTask>();
                    foreach (var projectTask in tasksForProject.Data)
                    {
                        var taskForProject = await _asanaApiClient.GetTaskAsync(projectTask.gid);
                        CheckResponseForErrors(taskForProject);

                        ((List<AsanaTask>)project.Tasks).Add(taskForProject.Data);

                        await Task.Delay(200);
                    }
                }

            }

            return project;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="task">The task to operate on.</param>
        /// <param name="project">The project to add the task to.</param>
        /// <returns></returns>
        public async Task AddProjectToTask(string task, string project)
        {
            var addTaskRq = new
            {
                data = new
                {
                    project = project
                }
            };

            var addTaskResp = await _asanaApiClient.AddProjectToTaskAsync(task, addTaskRq);
            CheckResponseForErrors(addTaskResp);
        }

        public async Task<IEnumerable<string>> AssignUsersToTask(string gid, IEnumerable<string> users)
        {
            List<string> usersList = new List<string>();
            foreach (var user in users)
            {
                var updateTaskRq = new AsanaRequest<PushAsanaTask>
                {
                    data = new PushAsanaTask
                    {
                        assignee = user
                    }
                };

                var updateUserResp = await _asanaApiClient.UpdateTaskAsync(gid, updateTaskRq);
                CheckResponseForErrors(updateUserResp);

                await Task.Delay(200);
            }

            return usersList;
        }

        private void CheckResponseForErrors<T>(AsanaResponse<T> asanaProject)
        {
            if (asanaProject.errors != null && asanaProject.errors.Any())
                throw new Exception($"Errors while executing requst - {String.Join(",", asanaProject.errors)}");
        }
    }
}
