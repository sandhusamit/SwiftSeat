using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SwiftSeat.Data.Entities;
using SwiftSeat.Contracts.Auth;
using SwiftSeat.Contracts.Users;
namespace SwiftSeat.API.Security;
public class TokenService(IConfiguration config) {
 public AuthResponse Issue(User u) {
 var expires = DateTime.UtcNow.AddHours(1);
 var claims = new[] {new Claim(ClaimTypes.NameIdentifier,u.UserId.ToString()),new Claim(ClaimTypes.Role,u.Role),new Claim(ClaimTypes.Name,u.FullName)};
 var token = new JwtSecurityToken("SwiftSeat","SwiftSeat.Web",claims,expires:expires,signingCredentials:new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),SecurityAlgorithms.HmacSha256));
 return new(new JwtSecurityTokenHandler().WriteToken(token),expires,new UserDto(u.UserId,u.FullName,u.Email,u.Role,u.IsActive,u.CreatedAtUtc));
 }
}