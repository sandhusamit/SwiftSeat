using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using SwiftSeat.Contracts.Auth;
using SwiftSeat.Contracts.Users;
using SwiftSeat.Web.Services;
using System.Security.Claims;
namespace SwiftSeat.Web.Controllers;
public class AccountsController(SwiftSeatApiClient api):Controller {
 [HttpGet] public IActionResult Login()=>View();
 [HttpPost] public async Task<IActionResult> Login(LoginRequest r){if(!ModelState.IsValid)return View(r);using var response=await api.SendAsync(HttpMethod.Post,"api/users/login",r);if(!response.IsSuccessStatusCode){ModelState.AddModelError("","Login failed");return View(r);}var a=await response.Content.ReadFromJsonAsync<AuthResponse>();if(a==null)return BadRequest();HttpContext.Session.SetString("jwt",a.AccessToken);var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,a.User.UserId.ToString()),new Claim(ClaimTypes.Name,a.User.FullName),new Claim(ClaimTypes.Role,a.User.Role)},"SwiftSeatCookie");await HttpContext.SignInAsync("SwiftSeatCookie",new ClaimsPrincipal(identity),new AuthenticationProperties{ExpiresUtc=a.ExpiresAtUtc});return RedirectToAction("Index","Home");}
 [HttpGet] public IActionResult Register()=>View();
 [HttpPost] public async Task<IActionResult> Register(CreateUserRequest r){if(!ModelState.IsValid)return View(r);using var response=await api.SendAsync(HttpMethod.Post,"api/users",r);if(response.IsSuccessStatusCode)return RedirectToAction(nameof(Login));ModelState.AddModelError("","Registration failed");return View(r);}
 [HttpPost] public async Task<IActionResult> Logout(){HttpContext.Session.Clear();await HttpContext.SignOutAsync("SwiftSeatCookie");return RedirectToAction(nameof(Login));}
 [Authorize] public async Task<IActionResult> Index(){var path=User.IsInRole("Admin")?"api/users":$"api/users/{User.FindFirstValue(ClaimTypes.NameIdentifier)}";using var r=await api.SendAsync(HttpMethod.Get,path,token:HttpContext.Session.GetString("jwt"));if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);var users=User.IsInRole("Admin")?await r.Content.ReadFromJsonAsync<List<UserDto>>():new List<UserDto>{(await r.Content.ReadFromJsonAsync<UserDto>())!};return View(users);}
 [Authorize,HttpPost] public async Task<IActionResult> Change(int id,string operation,string? fullName,string? email,string? role){var method=operation switch{"PUT"=>HttpMethod.Put,"PATCH"=>HttpMethod.Patch,"DELETE"=>HttpMethod.Delete,"HEAD"=>HttpMethod.Head,"ROLE"=>HttpMethod.Patch,_=>HttpMethod.Get};object? body=operation=="ROLE"?new{role}:operation is "PUT" or "PATCH"?new{fullName,email}:null;using var r=await api.SendAsync(method,$"api/users/{id}"+(operation=="ROLE"?"/role":""),body,HttpContext.Session.GetString("jwt"));TempData["Result"]=$"{operation}: {(int)r.StatusCode}";if(operation=="GET"&&r.IsSuccessStatusCode){var u=await r.Content.ReadFromJsonAsync<UserDto>();TempData["Result"]=$"GET: 200 — {u?.FullName} ({u?.Role})";}return RedirectToAction(nameof(Index));}
}
