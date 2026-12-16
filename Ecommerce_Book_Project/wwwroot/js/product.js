
$(document).ready(function () {
    loadDataTable();
})

function loadDataTable() {
    dataTable = $('#tblData').DataTable({
        "ajax": {
            "url": "/Admin/Product/GetAll"

        },
        "columns": [
            { "data": "title", "width": "15%" },
            { "data": "description", "width": "25%" },
            { "data": "author", "width": "20%" },
            { "data": "isbn", "width": "15%" },
            { "data": "price", "width": "10%" },

            {

                "data": "id",
                "render": function (data) {
                    return `
                      <div class="text-center">
                      <a href="/Admin/Product/Upsert/${data}" class="btn btn-info">
                      <i class="fas fa-edit"></i>
                      </a>
                      <a class="btn btn-danger" onClick=Delete('/Admin/Product/Delete/${data}')>
                      <i class="fas fa-trash"></i>
                      </a>
                      </div>
                       `;
                }
            }
        ],

    })
}
function Delete(url) {
    swal({
        title: "Want To Delete Data?",
        text: "Delete Information!!",
        buttons: true,
        icon: "warning",
        dangerMode: true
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
                        toastr.error(data.message);
                    }
                }
            });
        }

    });
}