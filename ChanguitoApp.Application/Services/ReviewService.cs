using ChanguitoApp.Application.Common.Exceptions;
using ChanguitoApp.Application.Common.Helpers;
using ChanguitoApp.Application.DTOs.Review;
using ChanguitoApp.Application.Interfaces;
using ChanguitoApp.Application.Interfaces.Security;
using ChanguitoApp.Application.Interfaces.Services;
using ChanguitoApp.Application.Mappers;
using FluentValidation;

namespace ChanguitoApp.Application.Services
{
    /// <summary>
    /// Reseñas de comercios. El autor gestiona las suyas; Admin puede gestionar todas.
    /// Un usuario solo puede reseñar una vez cada comercio.
    /// </summary>
    public class ReviewService : IReviewService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IValidator<CreateReviewDto> _createValidator;
        private readonly IValidator<UpdateReviewDto> _updateValidator;
        private readonly ICurrentUserService _currentUser;

        public ReviewService(
            IUnitOfWork unitOfWork,
            IValidator<CreateReviewDto> createValidator,
            IValidator<UpdateReviewDto> updateValidator,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _currentUser = currentUser;
        }

        public async Task<ReviewResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();

            var review = await _unitOfWork.Reviews.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Reseña", id);

            _currentUser.EnsureOwnerOrAdmin(review.UserId);
            return review.ToDto();
        }

        public async Task<List<ReviewResponseDto>> GetAllAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();

            if (_currentUser.IsAdmin())
            {
                var all = await _unitOfWork.Reviews.GetAllAsync(ct);
                return all.ToDtoList();
            }

            var mine = await _unitOfWork.Reviews.GetByUserAsync(userId, ct);
            return mine.ToDtoList();
        }

        public async Task<ReviewResponseDto> CreateAsync(CreateReviewDto dto, CancellationToken ct = default)
        {
            var userId = _currentUser.EnsureAuthenticated();
            await _createValidator.ValidateRequestAsync(dto, ct);

            _ = await _unitOfWork.Retails.GetByIdAsync(dto.RetailId, ct)
                ?? throw new NotFoundException("El comercio indicado no existe.");

            if (await _unitOfWork.Reviews.GetByUserAndRetailAsync(userId, dto.RetailId, ct) is not null)
            {
                throw new ConflictException("Ya reseñó este comercio.");
            }

            var review = dto.ToEntity();
            review.UserId = userId;

            await _unitOfWork.Reviews.AddAsync(review, ct);
            await _unitOfWork.SaveAsync(ct);

            return review.ToDto();
        }

        public async Task<ReviewResponseDto> UpdateAsync(Guid id, UpdateReviewDto dto, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();
            await _updateValidator.ValidateRequestAsync(dto, ct);

            var review = await _unitOfWork.Reviews.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Reseña", id);

            _currentUser.EnsureOwnerOrAdmin(review.UserId);

            review.ApplyUpdate(dto);
            _unitOfWork.Reviews.Update(review);
            await _unitOfWork.SaveAsync(ct);

            return review.ToDto();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _currentUser.EnsureAuthenticated();

            var review = await _unitOfWork.Reviews.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Reseña", id);

            _currentUser.EnsureOwnerOrAdmin(review.UserId);

            var deleted = await _unitOfWork.Reviews.SoftDeleteToggleAsync(id, ct)
                ?? throw NotFoundException.For("Reseña", id);

            await _unitOfWork.SaveAsync(ct);
            return deleted.IsDeleted;
        }
    }
}
