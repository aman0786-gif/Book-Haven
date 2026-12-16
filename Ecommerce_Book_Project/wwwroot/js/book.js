$(document).ready(function () {

    // ===== Initialize DataTable =====
    var table = $('#productTable').DataTable({
        "paging": true,
        "pageLength": 8,
        "lengthMenu": [4, 8, 12, 16, 20],
        "searching": true,
        "ordering": false,
        "info": true,
        "lengthChange": true,
        "dom": 'lrtip'
        // l = lenght menu
        // r = processing 
        // t = table
        // i = Information
        // p = pagignation

    });

    //  "Show entries" dropdown ko column-dropdown ke saath shift karo 
    $('.dataTables_length').appendTo('#showEntriesContainer');

    //  Search sirf button click par chalega 
    function performSearch() {
        var searchValue = $('#customSearchBox').val();
        var selectedColumn = $('#searchColumn').val();

        table.search('');
        table.columns().search('');

        if (selectedColumn === "all") {
            table.search(searchValue).draw();
        } else {
            table.column(selectedColumn).search(searchValue, false, true).draw();
        }
    }

    $('#searchBtn').on('click', function (e) {
        e.preventDefault();
        performSearch();
    });

    $('#searchColumn').on('change', function () {
        performSearch();
    });

    // ===== Reset button: search clear karke poori list wapas dikhao =====
    $('#resetBtn').on('click', function (e) {
        e.preventDefault();

        $('#customSearchBox').val('');       // search box khali karo
        $('#searchColumn').val('all');       // dropdown ko "All Books" par wapas set karo

        table.search('');                    // global search clear
        table.columns().search('');          // column-wise search clear
        table.draw();                        // table ko refresh karo (page bhi wapas 1 pe aa jayega)
    });

});