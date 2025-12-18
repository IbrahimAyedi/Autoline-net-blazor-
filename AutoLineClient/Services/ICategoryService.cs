using AutoLineSharedLibrary.Models;
using AutoLineSharedLibrary.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoLineClient.Services
{
    public interface ICategoryService
    {
        Action? CategoryAction { get; set; }

        Task<ServiceResponse> AddCategory(Category model);
        Task<List<Category>> GetAllCategories();

        List<Category> AllCategories { get; set; }
        Task RefreshCategories();
    }
}
