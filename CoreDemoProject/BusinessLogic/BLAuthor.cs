using CoreDemoProject.DbCalls;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;

namespace CoreDemoProject.BusinessLogic;

public interface IBLAuthor
{
    Task<Response<List<dtoAuthor>>> GetAllAsync();
}

public sealed class BLAuthor : IBLAuthor
{
    private readonly IDbAuthor _dbAuthor;

    public BLAuthor(IDbAuthor dbAuthor)
    {
        _dbAuthor = dbAuthor;
    }

    public async Task<Response<List<dtoAuthor>>> GetAllAsync()
    {
        List<dtoAuthor> lstAuthors = await _dbAuthor.GetAllAsync();
        return Response<List<dtoAuthor>>.Success(lstAuthors);
    }
}