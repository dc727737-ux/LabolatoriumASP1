using Microsoft.AspNetCore.Mvc;

namespace LabA1.Models;

public class BookDeleteViewModel
{
    [HiddenInput]
    public int Id { get; set; }
}