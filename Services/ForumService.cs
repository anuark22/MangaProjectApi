using Microsoft.Extensions.Configuration;
using Models;
using Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Services
{
    public class ForumService : IForumService
    {
        private readonly ICommonService _commonService;
        private readonly IImageStorageService _imageStorageService;
        private readonly IConfiguration _config;

        public ForumService(ICommonService commonService, IImageStorageService imageStorageService, IConfiguration config)
        {
            _commonService = commonService;
            _imageStorageService = imageStorageService;
            _config = config;
        }

        public Response<ForumPosts> GetPosts(int? postId = null, string? topic = null, string? subTopic = null, string sortBy = "Latest")
        {
            Response<ForumPosts> response = new();
            int action = 1;
            object param = new
            {
                Action = action,
                PostId = postId,
                Topic = topic,
                SubTopic = subTopic,
                SortBy = sortBy
            };

            response.Items = _commonService.Query<ForumPosts>("ForumProcedures", param, CommandType.StoredProcedure);
            response.ParseResponse(true);

            return response;
        }

        public async Task<Response<ForumPosts>> CreatePost(CreateForumPostDTO model, int userId)
        {
            Response<ForumPosts> response = new();
            int action = 2;
            object param = new
            {
                Action = action,
                model.Title,
                model.Content,
                model.Topic,
                model.SubTopic,
                UserId = userId
            };

            IEnumerable<DBClass> dbResponse = await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            var firstResult = dbResponse.FirstOrDefault();
            if (firstResult != null)
            {
                response.ParseExecution(firstResult.Status, firstResult.ErrorDescription);
            }
            else
            {
                response.ParseExecution(500, "Unexpected database error");
            }

            return response;
        }

        public async Task<Response<ForumPosts>> UpdatePost(UpdateForumPostDTO model, int userId)
        {
            Response<ForumPosts> response = new();
            int action = 3;
            object param = new
            {
                Action = action,
                model.PostId,
                model.Title,
                model.Content,
                model.Topic,
                model.SubTopic,
                UserId = userId
            };

            IEnumerable<DBClass> dbResponse = await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            var firstResult = dbResponse.FirstOrDefault();
            if (firstResult != null)
            {
                response.ParseExecution(firstResult.Status, firstResult.ErrorDescription);
            }
            else
            {
                response.ParseExecution(500, "Unexpected database error");
            }

            return response;
        }

        public async Task<Response<ForumPosts>> DeletePost(int postId, int userId, bool isAdmin = false)
        {
            Response<ForumPosts> response = new();
            int action = 4;
            object param = new { Action = action, PostId = postId };

            IEnumerable<DBClass> dbResponse = await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            var firstResult = dbResponse.FirstOrDefault();
            if (firstResult != null)
            {
                response.ParseExecution(firstResult.Status, firstResult.ErrorDescription);
            }
            else
            {
                response.ParseExecution(500, "Unexpected database error");
            }

            return response;
        }

        public async Task<Response<DBClass>> IncrementViews(int postId)
        {
            Response<DBClass> response = new();
            int action = 5;
            object param = new { Action = action, PostId = postId };

            await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            response.ParseExecution(200, null);
            return response;
        }

        public Response<ForumComments> GetComments(int postId, int? page = null, int? pageSize = null)
        {
            Response<ForumComments> response = new();
            int action = 6;
            object param = new { Action = action, PostId = postId, Page = page, PageSize = pageSize };

            response.Items = _commonService.Query<ForumComments>("ForumProcedures", param, CommandType.StoredProcedure);
            response.ParseResponse(true);

            return response;
        }

        public async Task<Response<ForumComments>> AddComment(CreateForumCommentDTO model, int userId)
        {
            Response<ForumComments> response = new();
            string? mediaUrl = string.IsNullOrWhiteSpace(model.MediaUrl) ? null : model.MediaUrl.Trim();

            if (model.MediaFile != null && model.MediaFile.Length > 0)
            {
                if (model.MediaFile.Length > 5 * 1024 * 1024)
                {
                    response.ParseExecution(400, "La imagen no puede superar los 5 MB.");
                    return response;
                }
                string fileName = await _imageStorageService.SaveImageAsWebpAsync(model.MediaFile, "Forum", 82);
                string baseUrl = (_config["DomainSettings:ImageUrl"] ?? "https://localhost:44311/Files/").TrimEnd('/') + "/";
                mediaUrl = $"{baseUrl}Forum/{fileName}";
            }

            if (string.IsNullOrWhiteSpace(model.Content) && string.IsNullOrWhiteSpace(mediaUrl))
            {
                response.ParseExecution(400, "Debes escribir un comentario o adjuntar una imagen/sticker.");
                return response;
            }

            int action = 7;
            object param = new
            {
                Action = action,
                model.PostId,
                UserId = userId,
                Content = model.Content ?? string.Empty,
                model.ParentCommentId,
                MediaUrl = mediaUrl
            };

            IEnumerable<DBClass> dbResponse = await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            var firstResult = dbResponse.FirstOrDefault();
            if (firstResult != null)
            {
                response.ParseExecution(firstResult.Status, firstResult.ErrorDescription);
            }
            else
            {
                response.ParseExecution(500, "Unexpected database error");
            }

            return response;
        }

        public Response<ForumReactionSummaryDTO> GetReactions(int postId, int? userId = null)
        {
            Response<ForumReactionSummaryDTO> response = new();
            object param = new { Action = 10, PostId = postId, UserId = userId };
            response.Items = _commonService.Query<ForumReactionSummaryDTO>("ForumProcedures", param, CommandType.StoredProcedure);
            response.ParseResponse(true);
            return response;
        }

        public async Task<Response<DBClass>> ToggleReaction(ToggleForumReactionDTO model, int userId)
        {
            Response<DBClass> response = new();
            if (string.IsNullOrWhiteSpace(model.ReactionKey) || model.ReactionKey.Length > 64)
            {
                response.ParseExecution(400, "Reacción inválida.");
                return response;
            }

            object param = new
            {
                Action = 9,
                model.PostId,
                model.CommentId,
                UserId = userId,
                ReactionKey = model.ReactionKey.Trim()
            };

            var dbRes = await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            var first = dbRes.FirstOrDefault();
            if (first != null)
            {
                response.ParseExecution(first.Status, first.ErrorDescription);
            }
            else
            {
                response.ParseExecution(500, "Unexpected database error");
            }
            return response;
        }

        public async Task<Response<ForumComments>> DeleteComment(int commentId, int userId, bool isAdmin = false)
        {
            Response<ForumComments> response = new();
            int action = 8;
            object param = new { Action = action, CommentId = commentId, UserId = isAdmin ? (int?)null : userId };

            IEnumerable<DBClass> dbResponse = await _commonService.QueryAsync<DBClass>("ForumProcedures", param, CommandType.StoredProcedure);
            var firstResult = dbResponse.FirstOrDefault();
            if (firstResult != null)
            {
                response.ParseExecution(firstResult.Status, firstResult.ErrorDescription);
            }
            else
            {
                response.ParseExecution(500, "Unexpected database error");
            }

            return response;
        }
    }
}
