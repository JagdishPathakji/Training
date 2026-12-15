using FrameworkDemo.Caching;
using FrameworkDemo.DbCalls;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models.DTO;
using FrameworkDemo.Models.POCO;
using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Net;
using System.Text;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace FrameworkDemo.BusinessLogic
{
    public static class BLAuth
    {
        public static Response<dtoRegisterResponse> Register(dtoRegisterRequest request)
        {
            Response<string> presaveValidation = ValidateBeforePresave(request);
            if (presaveValidation.IsError)
                return Response<dtoRegisterResponse>.Error(
                    presaveValidation.Message, presaveValidation.ErrorStatusCode.Value);

            UserAccount account = PresaveUser(request, presaveValidation.Data);
            Response<bool> saveValidation = ValidateBeforeSave(account);
            if (saveValidation.IsError)
                return Response<dtoRegisterResponse>.Error(
                    saveValidation.Message, saveValidation.ErrorStatusCode.Value);

            try
            {
                string conflict = Save(account);
                if (conflict != null)
                    return Response<dtoRegisterResponse>.Error(conflict, HttpStatusCode.Conflict);
            }
            catch (MySqlException exception)
            {
                if (exception.Number == 1062)
                    return Response<dtoRegisterResponse>.Error(
                        "Username or email is already registered.", HttpStatusCode.Conflict);
                throw;
            }

            AfterSave(account);

            return Response<dtoRegisterResponse>.Success(new dtoRegisterResponse
            {
                Message = "Registration successful.",
                UserId = account.UserId,
                Username = account.Username,
                Email = account.Email,
                Roles = account.Roles.ToArray()
            });
        }

        public static Response<string> ValidateBeforePresave(dtoRegisterRequest request)
        {
            if (request == null)
                return Response<string>.Error("Request body is required.", HttpStatusCode.BadRequest);
            IList<ValidationResult> modelErrors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), modelErrors, true))
                return Response<string>.Error(String.Join(" ", modelErrors), HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(request.RequestedRole))
                return Response<string>.Error("Choose Reader or Author.", HttpStatusCode.BadRequest);
            string role = request.RequestedRole.Trim();
            if (String.Equals(role, "Reader", StringComparison.OrdinalIgnoreCase))
                role = "Reader";
            else if (String.Equals(role, "Author", StringComparison.OrdinalIgnoreCase))
                role = "Author";
            else
                return Response<string>.Error(
                    "Public registration allows only Reader or Author.", HttpStatusCode.BadRequest);
            if (String.IsNullOrEmpty(request.Password))
                return Response<string>.Error("Password is required.", HttpStatusCode.BadRequest);
            if (Encoding.UTF8.GetByteCount(request.Password) > 72)
                return Response<string>.Error(
                    "Password must not exceed 72 UTF-8 bytes.", HttpStatusCode.BadRequest);
            return Response<string>.Success(role);
        }

        public static UserAccount PresaveUser(dtoRegisterRequest request, string role)
        {
            UserAccount account = new UserAccount
            {
                UserId = Guid.NewGuid(),
                Username = request.Username,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
            };
            account.Roles.Add(role);
            return account;
        }

        public static Response<bool> ValidateBeforeSave(UserAccount account)
        {
            if (account == null || account.UserId == Guid.Empty ||
                String.IsNullOrWhiteSpace(account.Username) ||
                String.IsNullOrWhiteSpace(account.Email) ||
                String.IsNullOrWhiteSpace(account.PasswordHash) ||
                account.Roles == null || account.Roles.Count != 1 ||
                (account.Roles[0] != "Reader" && account.Roles[0] != "Author"))
                return Response<bool>.Error(
                    "User data is invalid.", HttpStatusCode.InternalServerError);
            return Response<bool>.Success(true);
        }

        public static void AfterSave(UserAccount account)
        {
            if (account.Roles.Contains("Author"))
                ApiCache.Remove(ApiCache.AuthorsListKey);
        }

        public static string Save(UserAccount account)
        {
            return DbAuth.RegisterUser(account.UserId, account.Username,
                account.Email, account.PasswordHash, account.Roles[0]);
        }

        public static Response<dtoLoginResponse> Login(dtoLoginRequest request)
        {
            Response<bool> dtoValidation = ValidateLoginBeforePresave(request);
            if (dtoValidation.IsError)
                return Response<dtoLoginResponse>.Error(dtoValidation.Message, dtoValidation.ErrorStatusCode.Value);
            UserAccount account = DbAuth.GetAccountByIdentifier(request.Identifier);
            if (account == null || !BCrypt.Net.BCrypt.Verify(request.Password, account.PasswordHash))
                return Response<dtoLoginResponse>.Error(
                    "Invalid username/email or password.", HttpStatusCode.Unauthorized);

            int expiryMinutes = int.Parse(ConfigurationManager.AppSettings["JwtExpiryMinutes"]);
            string token = JwtTokenHelper.GenerateToken(
                account.UserId, account.Username, account.Roles.ToArray());
            return Response<dtoLoginResponse>.Success(new dtoLoginResponse
            {
                Message = "Login successful.",
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresIn = expiryMinutes * 60,
                UserId = account.UserId,
                Username = account.Username,
                Email = account.Email,
                Roles = account.Roles
            });
        }

        public static Response<bool> ValidateLoginBeforePresave(dtoLoginRequest request)
        {
            if (request == null)
                return Response<bool>.Error("Request body is required.", HttpStatusCode.BadRequest);
            IList<ValidationResult> errors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, true))
                return Response<bool>.Error(String.Join(" ", errors), HttpStatusCode.BadRequest);
            return Response<bool>.Success(true);
        }
    }
}
