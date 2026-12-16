$(document).on('click', '.delete-btn', function (e) {

    e.preventDefault();

    var id = $(this).data('id');

    swal({
        title: "Are you sure?",
        text: "Once deleted, you will not be able to recover this item!",
        icon: "warning",
        buttons: true,
        dangerMode: true
    })
        .then(function (willDelete) {

            if (willDelete) {

                $.ajax({
                    url: '/Customer/Cart/delete/' + id,
                    type: 'DELETE',

                    success: function (data) {

                        if (data.success) {

                            swal({
                                title: "Deleted!",
                                text: data.message,
                                icon: "success"
                            }).then(function () {
                                location.reload();
                            });

                        }
                        else {

                            swal({
                                title: "Error!",
                                text: data.message,
                                icon: "error"
                            });

                        }
                    },

                    error: function () {

                        swal({
                            title: "Error!",
                            text: "Something went wrong!",
                            icon: "error"
                        });

                    }
                });

            }

        });

});