using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AutoLineSharedLibrary.Models
{
    public class Category
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public DateTime? DateUploaded { get; set; }

        [JsonIgnore]
        public List<Product>? Products { get; set; }
    }
}
