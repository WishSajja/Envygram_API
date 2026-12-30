namespace Envygram_API.DTOs
{
    public class PostFeedDto
    {
        public IEnumerable<PostDto> Posts { get; set; }
            = new List<PostDto>();

        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }
}
