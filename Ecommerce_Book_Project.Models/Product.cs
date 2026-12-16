using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Ecommerce_Book_Project.Models
{
    public class Product
    {
        public int Id { get; set; }
        [Required]
        public string Title { get; set; }
        [Required]
        public string Description { get; set; }
        [Required]
        public string Author { get; set; }
        [Required]
        public string ISBN { get; set; }
        [Required]
        [Range(1, 1000)]
        public double ListPrice { get; set; } //600
        [Required]
        [Range(1, 1000)]
        public double Price {  get; set; } //550
        [Required]
        [Range (1, 1000)]
        public double Price50 {  get; set; } //500
        [Required]
        [Range(1,1000)]
        public double Price100 {  get; set; } //450
        [Display(Name = "Image Url")]
        public string ImageUrl {  get; set; }
        [Required]
        [Display(Name = "Category")]
        public int CategoryId {  get; set; }
        public Category Category { get; set; }
        [Required]
        [Display(Name ="Cover Type")]
        public int CoverTypeId {  get; set; }
        public CoverType CoverType { get; set; }
        //public bool IsDiscontinued { get; set; } = false;


        [NotMapped]
        public int TotalSold { get; set; }

    }
}
