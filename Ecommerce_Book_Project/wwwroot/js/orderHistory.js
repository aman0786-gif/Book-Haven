var dataTable;

$(document).ready(function () {
    loadDataTable();
});

function loadDataTable() {

    dataTable = $('#orderTable').DataTable({
        "ajax": {
            "url": "/Admin/OrderHistory/GetAll",
            "data": function (d) {

                d.fromDate = $('#fromDate').val();
                d.toDate = $('#toDate').val();

            }
        },

        "columns": [
            { "data": "date" },
            { "data": "name" },
            { "data": "email" },
            { "data": "amount" },
            { "data": "phoneNo" },
            {
                "data": "id",
                "render": function (data) {
                    return `
                        <div class="text-center">
                            <a href="/Admin/OrderHistory/Details/${data}" 
                               class="btn btn-primary btn-sm">
                                View Detail
                            </a>
                        </div>
                    `;
                }
            }
        ]
    });
}

$('#searchBtn').click(function () {

    var fromDate = $('#fromDate').val();
    var toDate = $('#toDate').val();

    $('#dateError').text("");

    if (!fromDate || !toDate) {
        $('#dateError').text("Please select both dates.");
        return;
    }

    if (fromDate >= toDate) {
        $('#dateError').text("To Date must be greater than From Date.");
        return;
    }

    dataTable.ajax.reload();

});