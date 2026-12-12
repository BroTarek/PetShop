
using PetShop.BackendV2.Domain.Entities;
using PetShop.BackendV2.Domain.Enums;
using PetShop.BackendV2.Domain.Interfaces.Repositories;

namespace PetShop.BackendV2.Application.Services;

public class AdminService
{
    private readonly IUserRepository _userRepository;
    private readonly IPostRepository _postRepository;
    private readonly IPetRepository _petRepository;

    public AdminService(IUserRepository userRepository, IPostRepository postRepository, IPetRepository petRepository)
    {
        _postRepository = postRepository;
        _userRepository = userRepository;
        _petRepository = petRepository;
    }

    private async Task<User> UpdateUserStatusAsync(string userId, AccountStatus status)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User with ID {userId} not found");

        user.AccountStatus = status;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);
        return user;
    }

    public Task<User> ActivateUserAsync(string userId) => UpdateUserStatusAsync(userId, AccountStatus.Approved);

    public Task<User> DeactivateUserAsync(string userId) => UpdateUserStatusAsync(userId, AccountStatus.Rejected);

    public Task<User> ApproveUserCreation(string userId) => UpdateUserStatusAsync(userId, AccountStatus.Approved);

    public Task<User> RejectUserCreation(string userId) => UpdateUserStatusAsync(userId, AccountStatus.Rejected);

    public Task<User> SuspendUserAsync(string userId) => UpdateUserStatusAsync(userId, AccountStatus.Suspended);

    public async Task<Post> ApprovePostCreation(string postId)
    {
        var post = await _postRepository.GetByIdAsync(postId)
            ?? throw new KeyNotFoundException($"Post with ID {postId} not found");

        post.IsActive = true;
        await _postRepository.UpdateAsync(post);
        return post;
    }

    public async Task<Post> RejectPostCreation(string postId)
    {
        var post = await _postRepository.GetByIdAsync(postId)
            ?? throw new KeyNotFoundException($"Post with ID {postId} not found");

        post.IsActive = false;
        post.IsDeleted = true;
        await _postRepository.UpdateAsync(post);
        return post;
    }

    public async Task<object> GetDashboardStatisticsAsync()
    {
        var users = await _userRepository.GetAllUsersAsync();
        var posts = await _postRepository.GetAllPostsAsync();
        var pets = await _petRepository.GetAllPetsAsync();
        
        return new {
            TotalUsers = users.Count,
            TotalPosts = posts.Count,
            TotalPets = pets.Count,
            PendingUsers = users.Count(u => u.AccountStatus == AccountStatus.Pending),
            PendingPosts = posts.Count(p => !p.IsActive && !p.IsDeleted),
            ApprovedPets = pets.Count(p => p.Status == PetStatus.Available || p.Status == PetStatus.Adopted)
        };
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _userRepository.GetByEmailAsync(email);
    }

    public async Task<List<User>> GetAllPendingUsers()
    {
        return await _userRepository.GetAllPendingUsers();
    }

    public async Task<List<Post>> GetAllPendingPosts()
    {
        return await _postRepository.GetAllPendingPosts();
    }

    public async Task DeletePostAsync(string postId)
    {
        await _postRepository.DeleteAsync(postId);
    }

    public async Task DeleteUserAsync(string userId)
    {
        await _userRepository.DeleteAsync(userId);
    }
}
