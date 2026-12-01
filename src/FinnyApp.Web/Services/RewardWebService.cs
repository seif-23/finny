using FinnyApp.BLL.Models;
using FinnyApp.DAL.Database;
using FinnyApp.DAL.Entities;
using FinnyApp.Web.Models.ModelViews;
using Microsoft.EntityFrameworkCore;

namespace FinnyApp.Web.Services
{
    public class RewardWebService
    {
        private readonly DContext _context;

        public RewardWebService(DContext context)
        {
            _context = context;
        }

        public async Task<ParentRewardsPageViewModel> GetParentRewardsAsync(int parentId)
        {
            var rewards = await _context.Set<Reward>()
                .Where(r => r.ParentID == parentId)
                .OrderBy(r => r.FinniesCost)
                .ToListAsync();

            return new ParentRewardsPageViewModel
            {
                Rewards = rewards
            };
        }

        public async Task<ServiceResult> CreateRewardAsync(int parentId, string title, int finniesCost)
        {
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult.Fail("Reward title is required.");

            if (finniesCost <= 0)
                return ServiceResult.Fail("Finnies cost must be greater than 0.");

            var parent = await _context.Set<Parent>().FindAsync(parentId);
            if (parent == null)
                return ServiceResult.Fail("Parent account not found.");

            var reward = new Reward
            {
                ParentID = parentId,
                Title = title.Trim(),
                FinniesCost = finniesCost,
                Parent = parent
            };

            _context.Set<Reward>().Add(reward);
            await _context.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> UpdateRewardAsync(int parentId, int rewardId, string title, int finniesCost)
        {
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult.Fail("Reward title is required.");

            if (finniesCost <= 0)
                return ServiceResult.Fail("Finnies cost must be greater than 0.");

            var reward = await _context.Set<Reward>()
                .FirstOrDefaultAsync(r => r.ID == rewardId && r.ParentID == parentId);

            if (reward == null)
                return ServiceResult.Fail("Reward not found.");

            reward.Title = title.Trim();
            reward.FinniesCost = finniesCost;

            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteRewardAsync(int parentId, int rewardId)
        {
            var reward = await _context.Set<Reward>()
                .FirstOrDefaultAsync(r => r.ID == rewardId && r.ParentID == parentId);

            if (reward == null)
                return ServiceResult.Fail("Reward not found.");

            var hasSelections = await _context.Set<ChildRewardSelection>()
                .AnyAsync(s => s.RewardID == rewardId);

            if (hasSelections)
                return ServiceResult.Fail("Cannot delete this reward because a child has already redeemed it.");

            _context.Set<Reward>().Remove(reward);
            await _context.SaveChangesAsync();
            return ServiceResult.Success();
        }

        public async Task<ChildRewardShopViewModel> GetChildRewardShopAsync(int childId)
        {
            var child = await _context.Set<Child>().FindAsync(childId);
            if (child == null)
                return new ChildRewardShopViewModel();

            var rewards = await _context.Set<Reward>()
                .Where(r => r.ParentID == child.ParentID)
                .OrderBy(r => r.FinniesCost)
                .ToListAsync();

            var history = await _context.Set<ChildRewardSelection>()
                .Include(s => s.Reward)
                .Where(s => s.ChildID == childId)
                .OrderByDescending(s => s.ID)
                .ToListAsync();

            return new ChildRewardShopViewModel
            {
                ChildId = child.ID,
                ChildName = child.Name,
                CurrentBalance = child.Finnies,
                AvailableRewards = rewards,
                RedeemedHistory = history
            };
        }

        public async Task<ServiceResult<int>> RedeemRewardAsync(int childId, int rewardId)
        {
            var child = await _context.Set<Child>().FindAsync(childId);
            if (child == null)
                return ServiceResult<int>.Fail("Child account not found.");

            var reward = await _context.Set<Reward>()
                .FirstOrDefaultAsync(r => r.ID == rewardId && r.ParentID == child.ParentID);

            if (reward == null)
                return ServiceResult<int>.Fail("Reward not found.");

            if (child.Finnies < reward.FinniesCost)
                return ServiceResult<int>.Fail("Insufficient Finnies balance to redeem this reward.");

            child.Finnies -= reward.FinniesCost;

            var selection = new ChildRewardSelection
            {
                ChildID = child.ID,
                RewardID = reward.ID,
                Status = true,
                Child = child,
                Reward = reward
            };

            _context.Set<ChildRewardSelection>().Add(selection);
            await _context.SaveChangesAsync();

            return ServiceResult<int>.Success(child.Finnies);
        }
    }
}
