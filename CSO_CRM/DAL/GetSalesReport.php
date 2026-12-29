  function GetSalesReport($sale_month,$sale_year, $user_id=-1, $store_type_id=-1, $reportType=1, $pageSize = 99999, $page = 1)
    {  	
		$user_id_filter = ($user_id==-1?"s.user_id":$user_id); //-1 means select all
	 	$store_type_filter ="";
	        $store_type_filter = "and s.lkup_store_type_id ".($store_type_id==-1?" <> 6 ":" =$store_type_id"); //-1 means select all
			
	         if($store_type_id == 8)
			{
				 $province_filter =" and s.province_id=2 ";
			}
			else
			{
				 $province_filter =" and s.province_id=1 ";
			}
                
        $SQL = "select distinct u.user_id, concat_ws(\" \", u.first_name, u.last_name) as name
	            from user_sales_summary s
	            inner join users u on s.user_id = u.user_id
	            where s.user_id = $user_id_filter and s.sale_month = $sale_month and s.sale_year=$sale_year
	            $store_type_filter 
	            order by name
            ";
            
        $rs["user_details"] = $this->db->getAll($SQL);
        
        if (count($rs["user_details"]) <= 0)
        {
            $this->file_format_error .= "Error: data doesn't exist for the specified month.";
            $bRet = false;
            return false;
        }
        
        $SQL = "select lkup_store_type_id, caption, license_name
            from lkup_store_types
            ";
        $rs["store_type_details"] = $this->db->getAll($SQL);
     
        if ($reportType == 1) //summary report -- for HTML
        {
            $SQL = "SELECT s.user_id, s.customer_id, s.licensee_no, l.license_name type, l.license_name, c.customer_name, c.billing_address_city as city,
					concat_ws(\" \", concat_ws(\"-\", c.billing_address_unit, c.billing_address_street_number), c.billing_address_street) as address,
					sum(cases_sold * case_value) as total_cases,sum(unit_sales) total_bts_sold, sum(unit_sales * profit_per_unit) as total_profit,
					sum(unit_sales * price_winery) as total_sales, 
					sum(unit_sales * price_per_unit) as rt_sales, 
					s.is_international 
					from ssds_sales s
					inner join customers c on c.customer_id = s.customer_id and c.deleted =0
					inner join lkup_store_types l on c.lkup_store_type_id = l.lkup_store_type_id
					where s.customer_id <>0 and s.wine_id<>0 and MONTH(sale_date)=$sale_month and YEAR(sale_date)=$sale_year
					and s.user_id = $user_id_filter
					$store_type_filter
					$province_filter
					
					group by customer_id, user_id
					order by user_id, total_sales desc,  customer_name,c.licensee_number asc
                 	";
        }
      
        else if ($reportType == 2) //detailed report -- for Excel
        {// wine ; then beer
            $SQL = "SELECT  s.user_id, s.customer_id, s.licensee_no, l.license_name, c.customer_name, c.billing_address_city as city,
					concat_ws(\" \", concat_ws(\"-\", c.billing_address_unit, c.billing_address_street_number), c.billing_address_street) as address,
					s.SKUA, s.wine_id, w.wine_name, b.size_value as liters, cl.caption as type, s.is_international,
					e.billing_address_country as country, sum(unit_sales) as bottles_sold,
					round(sum((unit_sales/w.bottles_per_case) * s.case_value),2) as cases_sold,
					round(sum((unit_sales/w.bottles_per_case)),2) as cases,
					sum(unit_sales * s.profit_per_unit) as total_profit,
					sum(unit_sales * s.price_winery) as total_sales,
					sum(unit_sales * s.price_per_unit) as rt_sales,
					s.profit_per_unit as profit_per_bottle
					from ssds_sales s
					inner join customers c on c.customer_id = s.customer_id and c.deleted =0
					inner join lkup_store_types l on c.lkup_store_type_id = l.lkup_store_type_id
					inner join wines w on w.wine_id = s.wine_id and s.product_id=1
					inner join lkup_bottle_sizes b on w.lkup_bottle_size_id = b.lkup_bottle_size_id
					inner join estates e on w.estate_id=e.estate_id
					inner join lkup_wine_color_types cl on w.lkup_wine_color_type_id = cl.lkup_wine_color_type_id
					where s.customer_id <>0 and s.wine_id<>0 and MONTH(sale_date)=$sale_month and YEAR(sale_date)=$sale_year
					and	s.user_id = $user_id_filter
					$store_type_filter
					$province_filter	
						
					and s.product_id=1			
					group by customer_id, user_id, wine_id
					union
					
					SELECT  s.user_id, s.customer_id, s.licensee_no, l.license_name, c.customer_name, c.billing_address_city as city,
					concat_ws(\" \", concat_ws(\"-\", c.billing_address_unit, c.billing_address_street_number), c.billing_address_street) as address,
					s.SKUA, s.wine_id, w.beer_name wine_name, b.size_value as liters, cl.caption as type, s.is_international,
					e.billing_address_country as country, sum(unit_sales) as bottles_sold,
					round(sum(cases_sold * s.case_value),2) as cases_sold, 
					round(sum(cases_sold),2) as cases, 
					sum(unit_sales * s.profit_per_unit) as total_profit,
					sum(unit_sales * s.price_winery) as total_sales,
					sum(unit_sales * s.price_per_unit) as rt_sales,
					s.profit_per_unit as profit_per_bottle
					from ssds_sales s
					inner join customers c on c.customer_id = s.customer_id and c.deleted =0
					inner join lkup_store_types l on c.lkup_store_type_id = l.lkup_store_type_id
					inner join beers w on w.beer_id = s.wine_id and s.product_id=2
					inner join lkup_beer_sizes b on w.lkup_beer_size_id = b.lkup_beer_size_id
					inner join estates e on w.estate_id=e.estate_id
					inner join lkup_beer_types cl on w.lkup_beer_type_id = cl.lkup_beer_type_id
					where s.customer_id <>0 and s.wine_id<>0 and MONTH(sale_date)=$sale_month and YEAR(sale_date)=$sale_year
					and	s.user_id = $user_id_filter
					$store_type_filter
					$province_filter
					and s.product_id =2					
					group by customer_id, user_id, wine_id
					
					order by user_id asc,  customer_name asc, licensee_no asc, wine_name asc,country asc, is_international desc
					";
					
        }
        
        $pagedRS = & PagedDataSet::getInstance("db");
         
        $pagedRS->setPageSize($pageSize);
        $pagedRS->setCurrentPage($page);
        if (!$pagedRS->load($SQL))
        {
            $this->file_format_error .= "Error: unable to get report data.";
            $bRet = false;
            return false;
        }
        
        $rs["total_records"]=$pagedRS->getTotalRecordCount();
        $rs["sales_details"] = $pagedRS;
        
 	          $SQL = "select s.user_id, s.total_cases, s.total_units,  s.total_canadian_profit, s.total_international_profit,
	                    s.total_profit, avg_profit_per_case,
	                    s.total_canadian_cases, s.total_international_cases, s.total_sales, s.total_retail
	                    from user_sales_summary s
	                    where s.user_id = $user_id_filter	  
			
	                    and s.sale_month=$sale_month and s.sale_year=$sale_year
	                    order by user_id,s.total_canadian_cases desc
	                ";
	   
      
        $rs["summary_details"] = $this->db->getAll($SQL);
        
        if($commissionType==2)// BCLDB
        {
             $SQL ="select   sum(if(is_international=1, cases_sold, 0)) as total_international_real_cases,
	                    sum(cases_sold) as total_real_cases
	                    from ssds_sales s
	                    where s.customer_id <>0 and s.wine_id<>0 and MONTH(s.sale_date)=$sale_month and YEAR(s.sale_date)=$sale_year
	                    and s.user_id = $user_id_filter
	            and lkup_store_type_id = 6
	  					$province_filter          
	                    group by user_id
	                    order by user_id";
        }      
        else if($commissionType==3)// BCLDB & licensee
        {
            
                $SQL ="select   total_international_cases as total_international_real_cases
                from user_sales_summary s
                where  s.sale_month=$sale_month and s.sale_year=$sale_year
                and s.user_id = $user_id_filter
              
                and lkup_store_type_id <>6 
				$province_filter          
                group by user_id
                order by user_id";
        }      
        else
        {
  		    $SQL ="select   sum(if(is_international=1, cases_sold, 0)) as total_international_real_cases,
	                    sum(cases_sold) as total_real_cases
	                    from ssds_sales s
	                    where s.customer_id <>0 and s.wine_id<>0 and MONTH(s.sale_date)=$sale_month and YEAR(s.sale_date)=$sale_year
	                    and s.user_id = $user_id_filter
	            and lkup_store_type_id <> 6
	  					$province_filter          
	                    group by user_id
	                    order by user_id";
        }
        $rs["summary_real_cases"] = $this->db->getAll($SQL);
         if($this->isNewRule($sale_year,$sale_month))
        {
	        $rs["commission_details"] = $this->GetSalesCommissionsReport($sale_month,$sale_year, $user_id);	
		}
		else
		{
	        $rs["commission_details"] = $this->GetCommissionsReport($sale_month,$sale_year, $user_id, $store_type_id);
        }
        
        return $rs;
        
    }