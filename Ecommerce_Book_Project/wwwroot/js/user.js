var dataTable;
$(document).ready(function () {
    loadDataTable();
});

function loadDataTable() {
    dataTable = $('#usrData').DataTable({
        "ajax": {
            "url": "/Admin/User/GetAll",
            "type": "GET",
            "datatype": "json",
            "error": function () {
                if (typeof toastr !== "undefined") {
                    toastr.error("Unable to load user details.");
                }
            }
        },
        "columns": [
            { "data": "name", "defaultContent": "", "width": "18%" },
            { "data": "email", "defaultContent": "", "width": "20%" },
            { "data": "phoneNumber", "defaultContent": "", "width": "14%" },
            { "data": "company.name", "defaultContent": "", "width": "16%" },
            { "data": "role", "defaultContent": "", "width": "14%" },
            {
                "data": {
                    "id": "id",
                    "lockoutEnd": "lockoutEnd"
                },
                "width": "18%",
                "render": function (data) {
                    var today = new Date().getTime();
                    var lockout = data.lockoutEnd ? new Date(data.lockoutEnd).getTime() : 0;
                    if (lockout > today) {
                        return `
                        <div class="text-center">
                            <a class="btn btn-danger btn-sm px-3" style="cursor:pointer;" onclick="LockUnLock('${data.id}')">
                                <i class="fas fa-lock-open me-1"></i> Unlock
                            </a>
                        </div>`;
                    } else {
                        return `
                        <div class="text-center">
                            <a class="btn btn-success btn-sm px-3" style="cursor:pointer;" onclick="LockUnLock('${data.id}')">
                                <i class="fas fa-lock me-1"></i> Lock
                            </a>
                        </div>`;
                    }
                }
            }
        ]
    });
}

function LockUnLock(id) {
    $.ajax({
        url: "/Admin/User/LockUnlock",
        type: "POST",
        data: JSON.stringify(id),
        contentType: "application/json",
        success: function (data) {
            if (data.success) {
                toastr.success(data.message);
                dataTable.ajax.reload();
            } else {
                toastr.error(data.message);
                dataTable.ajax.reload();
            }
        }
    });
}
