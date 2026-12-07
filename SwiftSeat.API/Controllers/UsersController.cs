using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Entities;
using SwiftSeat.Data.Repositories;
using SwiftSeat.Contracts.Users;
using SwiftSeat.Contracts.Auth;
using SwiftSeat.API.Security;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
namespace SwiftSeat.API.Controllers;
[ApiController, Route("api/users"), Authorize]
public class UsersController(IUserRepository repo, IPasswordHasher<User> hasher, TokenService tokens):ControllerBase {
 static UserDto Dto(User u)=>new(u.UserId,u.FullName,u.Email,u.Role,u.IsActive,u.CreatedAtUtc);
 bool Own(int id)=>User.IsInRole("Admin") || User.FindFirstValue(ClaimTypes.NameIdentifier)==id.ToString();
 [HttpGet,Authorize(Roles="Admin")] public async Task<IActionResult> All()=>Ok((await repo.GetAllAsync()).Select(Dto));
 [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id)=>!Own(id)?Forbid():await repo.GetByIdAsync(id) is User u?Ok(Dto(u)):NotFound();
 [HttpHead("{id:int}")] public async Task<IActionResult> Head(int id)=>!Own(id)?Forbid():await repo.ExistsAsync(id)?Ok():NotFound();
 [HttpPost,AllowAnonymous] public async Task<IActionResult> Create(CreateUserRequest r){
 var email=r.Email.Trim().ToLowerInvariant(); if(await repo.GetByEmailAsync(email)!=null)return Conflict();
 var u=new User{Email=email,FullName=r.FullName.Trim(),Role="Customer",IsActive=true}; u.PasswordHash=hasher.HashPassword(u,r.Password);
 await repo.AddAsync(u); try{await repo.SaveChangesAsync();}catch(DbUpdateException){return Conflict();} return CreatedAtAction(nameof(Get),new{id=u.UserId},Dto(u)); }
 [HttpPost("login"),AllowAnonymous] public async Task<IActionResult> Login(LoginRequest r){var u=await repo.GetByEmailAsync(r.Email.Trim().ToLowerInvariant()); if(u==null || !u.IsActive || hasher.VerifyHashedPassword(u,u.PasswordHash,r.Password)==PasswordVerificationResult.Failed)return Unauthorized(); return Ok(tokens.Issue(u));}
 [HttpPut("{id:int}")] public Task<IActionResult> Put(int id,UpdateUserRequest r)=>Change(id,r.FullName,r.Email);
 [HttpPatch("{id:int}")] public Task<IActionResult> Patch(int id,UserPatch r)=>Change(id,r.FullName,r.Email);
 async Task<IActionResult> Change(int id,string? name,string? email){if(!Own(id))return Forbid();var u=await repo.GetByIdAsync(id);if(u==null)return NotFound();if(name!=null){if(string.IsNullOrWhiteSpace(name)||name.Length>150)return BadRequest();u.FullName=name.Trim();}if(email!=null){email=email.Trim().ToLowerInvariant();if(email.Length>254||!new EmailAddressAttribute().IsValid(email))return BadRequest();var existing=await repo.GetByEmailAsync(email);if(existing!=null&&existing.UserId!=id)return Conflict();u.Email=email;}try{await repo.SaveChangesAsync();}catch(DbUpdateException){return Conflict();}return Ok(Dto(u));}
 [HttpPatch("{id:int}/role"),Authorize(Roles="Admin")] public async Task<IActionResult> Role(int id,RoleChange r){if(r.Role is not ("Customer" or "Organizer" or "Admin"))return BadRequest();if(User.FindFirstValue(ClaimTypes.NameIdentifier)==id.ToString())return BadRequest();var u=await repo.GetByIdAsync(id);if(u==null)return NotFound();u.Role=r.Role;await repo.SaveChangesAsync();return Ok(Dto(u));}
 [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id){if(!Own(id))return Forbid();var u=await repo.GetByIdAsync(id);if(u==null)return NotFound();if(u.Role=="Admin")return BadRequest();u.IsActive=false;await repo.SaveChangesAsync();return NoContent();}
 public record UserPatch(string? FullName,string? Email); public record RoleChange(string Role);
}