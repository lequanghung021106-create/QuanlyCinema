using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;

namespace Cinema.BLL
{
    public interface IDatVeService
    {
        Task<KetQuaGiuGhe> GiuGheAsync(GiuGheRequest request);
        Task<dynamic?> HoanVeAsync(HoanVeRequest request);
        Task<bool> DoiGheAsync(DoiGheRequest request);
    }

    public class DatVeService : IDatVeService
    {
        private readonly IDatVeRepository _repo;
        public DatVeService(IDatVeRepository repo) => _repo = repo;

        public Task<KetQuaGiuGhe> GiuGheAsync(GiuGheRequest request) => _repo.GiuGheAsync(request);
        public Task<dynamic?> HoanVeAsync(HoanVeRequest request) => _repo.HoanVeAsync(request);
        public Task<bool> DoiGheAsync(DoiGheRequest request) => _repo.DoiGheAsync(request);
    }
}