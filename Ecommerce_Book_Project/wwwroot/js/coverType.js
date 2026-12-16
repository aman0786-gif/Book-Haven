var dataTable;
$(document).ready(function () {
    loadDataTable();
});

function loadDataTable() {
    dataTable = $('#tblData').DataTable({
        "ajax": {
            "url": "/admin/coverType/GetAll"
        },
        "columns": [
           
            
            { "data": "name", "width": "70%" },
            {
                "data": "id",
                "render": function (data) {
                    return `
                    
                    <a href="/Admin/CoverType/Upsert/${data}" class ="btn btn-info">
                    <i class="fas fa-edit"></i>
                    </a>
                    <a class="btn btn-danger" onClick=Delete('/Admin/CoverType/Delete/${data}')>
                    <i class="fas fa-trash"></i>
                    </a>
                    
                    `
                }
            }
        ]
    })
}
function Delete(url) {
    // alert(url)
    swal({
        title: "Want To Delete Data?",
        text: "Delete Information!",
        icon:"warning",
        buttons: true,
        dangerModel:true
    }).then((willDelete) => {
        if (willDelete) {
            $.ajax({
                url: url,
                type: "DELETE",
                success: function (data) {
                    if (data.success) {
                        toastr.success(data.message);
                        dataTable.ajax.reload();
                    }
                    else {
                        toastr.error(data.message)
                    }
                }


            })
        }
    })
}